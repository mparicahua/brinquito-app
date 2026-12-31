using Brinquito.Core.Modelo;
using Brinquito.Core.Protocolo;

namespace Brinquito.Core.Logica;

/// <summary>Qué hay que hacer después de una tecla, además de dejarla pasar o no.</summary>
public enum AccionDeTecla
{
    /// <summary>Nada más.</summary>
    Ninguna,

    /// <summary>Cambió el estado del teclado del dispositivo: mandar <see cref="DecisionDeTecla.Teclas"/>.</summary>
    Teclas,

    /// <summary>Se presionó la tecla de regreso (RF-6.1, RF-12.1).</summary>
    Regreso,

    /// <summary><c>Ctrl</c> y <c>Alt</c> reales están abajo: puede venir <c>Ctrl+Alt+Supr</c> (RF-11.3, RF-7.4).</summary>
    CtrlAlt,
}

/// <summary>Lo que <see cref="KeyRouter"/> decidió para una tecla.</summary>
/// <param name="Consumir"><c>true</c> si la tecla no debe llegar a Windows.</param>
/// <param name="Accion">Qué más hay que hacer.</param>
/// <param name="Teclas">El nuevo estado del teclado, cuando <paramref name="Accion"/> es <see cref="AccionDeTecla.Teclas"/>.</param>
public readonly record struct DecisionDeTecla(bool Consumir, AccionDeTecla Accion, Teclas? Teclas = null)
{
    public static DecisionDeTecla PasarAWindows { get; } = new(false, AccionDeTecla.Ninguna);

    public static DecisionDeTecla Tragar { get; } = new(true, AccionDeTecla.Ninguna);
}

/// <summary>
/// Decide adónde va cada tecla (design.md §11.2): a Windows, al dispositivo o a ninguno, y lleva qué teclas están
/// abajo en el dispositivo. Lógica pura: lo llama el gancho de teclado de Windows en su hilo, y el controlador lo
/// captura y lo libera al cambiar de modo. Usa un candado corto y nunca espera nada.
/// </summary>
/// <remarks>
/// Reglas (requirements.md §8): en Modo dispositivo todo va al dispositivo salvo las teclas multimedia e
/// <c>Impr Pant</c> (RF-11.4, RF-11.5); <c>Win</c>, <c>Alt+Tab</c> y <c>Alt+F4</c> también van al dispositivo (RF-11.2).
/// <c>Ctrl</c> derecho es la tecla de regreso y nunca va al dispositivo (RF-12.1). El <c>Ctrl</c> izquierdo falso de
/// <c>AltGr</c> no se manda (RF-10.5). Una tecla que bajó en un modo sube en ese mismo modo (RF-12.3, RF-12.4).
/// </remarks>
public sealed class KeyRouter
{
    private const int VkControlIzquierdo = 0xA2;
    private const int VkControlDerecho = 0xA3;
    private const int VkAltIzquierdo = 0xA4;
    private const int VkAltDerecho = 0xA5;
    private const int MarcaCtrlFalso = 0x200;

    private readonly Lock _candado = new();

    // Teclas abajo en el dispositivo: identificador de posición → código HID, y el orden en que bajaron.
    private readonly Dictionary<int, byte> _enDispositivo = [];
    private readonly List<byte> _orden = [];

    // Teclas que bajaron en Windows y siguen abajo (sus repeticiones y su "soltar" son de Windows).
    private readonly HashSet<int> _deWindows = [];

    // Teclas que bajaron hacia el dispositivo y siguen abajo después de volver a la PC: su "soltar" se descarta.
    private readonly HashSet<int> _aTragar = [];

    private bool _capturado;
    private bool _ctrlDerechoAbajo;
    private bool _ctrlIzquierdoAbajo;
    private bool _altIzquierdoAbajo;
    private bool _altDerechoAbajo;

    /// <summary>Teclas virtuales que siempre se quedan en Windows: multimedia, navegador, correo e <c>Impr Pant</c>.</summary>
    public static bool SeQuedaEnWindows(int teclaVirtual) => teclaVirtual is 0x2C or 0x5F or (>= 0xA6 and <= 0xB7);

    /// <summary><c>true</c> mientras el teclado está en el dispositivo.</summary>
    public bool Capturado
    {
        get
        {
            lock (_candado)
            {
                return _capturado;
            }
        }
    }

    /// <summary>Desde ahora, las teclas van al dispositivo (al entrar en Modo dispositivo).</summary>
    public void Capturar()
    {
        lock (_candado)
        {
            _capturado = true;
        }
    }

    /// <summary>
    /// Desde ahora, las teclas van a Windows. Lo que quedó abajo en el dispositivo se olvida (el controlador manda
    /// <see cref="Teclas.Vacio"/>) y su "soltar" se descartará (RF-12.2, RF-12.3).
    /// </summary>
    public void Liberar()
    {
        lock (_candado)
        {
            _capturado = false;
            _aTragar.UnionWith(_enDispositivo.Keys);
            _enDispositivo.Clear();
            _orden.Clear();
        }
    }

    /// <summary>Decide qué hacer con una tecla.</summary>
    public DecisionDeTecla Procesar(KeyStroke tecla)
    {
        lock (_candado)
        {
            var id = Identificador(tecla);

            // Una tecla que quedó abajo al volver a la PC: su "soltar" no es de Windows (RF-12.3).
            if (_aTragar.Contains(id))
            {
                if (!tecla.Down)
                {
                    _aTragar.Remove(id);
                    return DecisionDeTecla.Tragar;
                }

                if (_capturado)
                {
                    return DecisionDeTecla.Tragar;
                }

                _aTragar.Remove(id); // Se volvió a presionar en Windows: desde ahora es de Windows.
            }

            if ((tecla.ScanCode & MarcaCtrlFalso) != 0)
            {
                // Ctrl izquierdo falso de AltGr (RF-10.5).
                return _capturado ? DecisionDeTecla.Tragar : DecisionDeTecla.PasarAWindows;
            }

            if (tecla.VirtualKey == VkControlDerecho)
            {
                return ControlDerecho(tecla, id);
            }

            var ctrlAlt = ActualizarCtrlAlt(tecla);

            // Una tecla que bajó en Windows sigue siendo de Windows hasta que sube (RF-12.4).
            if (_deWindows.Contains(id))
            {
                if (!tecla.Down)
                {
                    _deWindows.Remove(id);
                }

                return ctrlAlt ? new DecisionDeTecla(false, AccionDeTecla.CtrlAlt) : DecisionDeTecla.PasarAWindows;
            }

            if (!_capturado || SeQuedaEnWindows(tecla.VirtualKey))
            {
                if (tecla.Down)
                {
                    _deWindows.Add(id);
                }

                return ctrlAlt ? new DecisionDeTecla(false, AccionDeTecla.CtrlAlt) : DecisionDeTecla.PasarAWindows;
            }

            if (ctrlAlt)
            {
                // Ctrl+Alt reales en Modo dispositivo: el mouse vuelve a la PC antes de un posible Ctrl+Alt+Supr.
                return new DecisionDeTecla(true, AccionDeTecla.CtrlAlt);
            }

            return AlDispositivo(tecla, id);
        }
    }

    private static int Identificador(KeyStroke tecla) => (tecla.ScanCode & 0xFF) | (tecla.Extended ? 0x100 : 0);

    private DecisionDeTecla ControlDerecho(KeyStroke tecla, int id)
    {
        var yaEstaba = _ctrlDerechoAbajo;
        _ctrlDerechoAbajo = tecla.Down;
        if (!tecla.Down)
        {
            return _capturado ? DecisionDeTecla.Tragar : DecisionDeTecla.PasarAWindows;
        }

        if (yaEstaba)
        {
            return _capturado ? DecisionDeTecla.Tragar : DecisionDeTecla.PasarAWindows;
        }

        if (_capturado)
        {
            // Su "soltar" llegará ya en la PC: no es de Windows.
            _aTragar.Add(id);
            return new DecisionDeTecla(true, AccionDeTecla.Regreso);
        }

        return new DecisionDeTecla(false, AccionDeTecla.Regreso);
    }

    /// <summary>Lleva <c>Ctrl</c> izquierdo y <c>Alt</c>; <c>true</c> justo cuando los dos quedan abajo.</summary>
    private bool ActualizarCtrlAlt(KeyStroke tecla)
    {
        var antes = _ctrlIzquierdoAbajo && (_altIzquierdoAbajo || _altDerechoAbajo);
        switch (tecla.VirtualKey)
        {
            case VkControlIzquierdo:
                _ctrlIzquierdoAbajo = tecla.Down;
                break;
            case VkAltIzquierdo:
                _altIzquierdoAbajo = tecla.Down;
                break;
            case VkAltDerecho:
                _altDerechoAbajo = tecla.Down;
                break;
            default:
                return false;
        }

        var ahora = _ctrlIzquierdoAbajo && (_altIzquierdoAbajo || _altDerechoAbajo);
        return ahora && !antes;
    }

    private DecisionDeTecla AlDispositivo(KeyStroke tecla, int id)
    {
        var hid = ScanCodeToHid.Buscar(tecla.ScanCode, tecla.Extended);
        if (hid == 0)
        {
            // Sin código conocido: no llega a Windows ni al dispositivo (RF-9.2).
            return DecisionDeTecla.Tragar;
        }

        if (tecla.Down)
        {
            if (!_enDispositivo.TryAdd(id, hid))
            {
                // Repetición de Windows: la repetición la hace Android (RF-9.3).
                return DecisionDeTecla.Tragar;
            }

            if (!ScanCodeToHid.EsModificador(hid))
            {
                _orden.Add(hid);
            }
        }
        else
        {
            if (!_enDispositivo.Remove(id, out var soltada))
            {
                return DecisionDeTecla.Tragar;
            }

            _orden.Remove(soltada);
        }

        return new DecisionDeTecla(true, AccionDeTecla.Teclas, Estado());
    }

    private Teclas Estado()
    {
        byte modificadores = 0;
        foreach (var hid in _enDispositivo.Values)
        {
            if (ScanCodeToHid.EsModificador(hid))
            {
                modificadores |= (byte)(1 << (hid - ScanCodeToHid.PrimerModificador));
            }
        }

        return Teclas.Desde(modificadores, _orden);
    }
}
