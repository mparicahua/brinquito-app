using Brinquito.Core.Equipos;
using Brinquito.Core.Modelo;
using Brinquito.Core.Puertos;

namespace Brinquito.Core.Localhost;

/// <summary>Cómo está un puerto compartido, para el menú (RF-E4.1, RF-E4.5, RF-E4.8).</summary>
/// <param name="Equipos">Nombres de los equipos donde ya está compartido.</param>
/// <param name="Avisos">Frases para lo que no se pudo ("5500: ya lo usa otra herramienta en el POCO F5 Pro").</param>
public sealed record EstadoDePuerto(int Puerto, IReadOnlyList<string> Equipos, IReadOnlyList<string> Avisos);

/// <summary>
/// Mantiene los puertos compartidos en todos los equipos conectados (RF-E4, ADR 0016): revisa cada
/// <see cref="Intervalo"/> y cuando cambian los equipos o los puertos, repone lo que ADB perdió y quita solo lo suyo.
/// Funciona aunque no haya agente ni sesión (RF-E4.4).
/// </summary>
public sealed class CompartirLocalhost
{
    /// <summary>Cada cuánto se revisan los equipos (RF-E4.4, RNF-E2).</summary>
    public static readonly TimeSpan Intervalo = TimeSpan.FromSeconds(5);

    private readonly IPortForwarding _adb;
    private readonly TimeProvider _tiempo;
    private readonly Action<string> _registro;
    private readonly Lock _cerrojo = new();
    private readonly HashSet<PuertoEnEquipo> _propios = [];
    private int[] _puertos = [];
    private DeviceInfo[] _equipos = [];
    private IReadOnlyList<EstadoDePuerto> _estados = [];
    private TaskCompletionSource _senal = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public CompartirLocalhost(IPortForwarding adb, TimeProvider tiempo, Action<string>? registro = null)
    {
        ArgumentNullException.ThrowIfNull(adb);
        ArgumentNullException.ThrowIfNull(tiempo);
        _adb = adb;
        _tiempo = tiempo;
        _registro = registro ?? (_ => { });
    }

    /// <summary>Cambiaron <see cref="Estados"/>. Puede avisarse desde cualquier hilo.</summary>
    public event Action? EstadosCambiados;

    /// <summary>Un estado por puerto compartido, en el orden de la lista.</summary>
    public IReadOnlyList<EstadoDePuerto> Estados
    {
        get
        {
            lock (_cerrojo)
            {
                return _estados;
            }
        }
    }

    /// <summary>El texto de la línea de un puerto en el submenú Compartir localhost (RF-E4.1, RF-E4.7).</summary>
    public static string TextoDelMenu(int puerto, bool compartido, EstadoDePuerto? estado, EscuchaEnPc escucha)
    {
        var texto = $"localhost:{puerto}";
        if (!compartido)
        {
            return texto;
        }

        return escucha switch
        {
            EscuchaEnPc.Nada => texto + " · nada escucha en la PC",
            EscuchaEnPc.SoloIpv6 => texto + " · escucha solo en IPv6; arráncalo con 127.0.0.1",
            _ when estado is null || estado.Equipos.Count == 0 => texto + " · esperando un equipo",
            _ => texto + " · en " + Lista(estado.Equipos),
        };
    }

    /// <summary>Los puertos marcados como compartidos (RF-E4.3). Despierta la revisión.</summary>
    public void PonerPuertos(IEnumerable<int> compartidos)
    {
        ArgumentNullException.ThrowIfNull(compartidos);
        lock (_cerrojo)
        {
            _puertos = [.. compartidos.Distinct()];
        }

        Despertar();
    }

    /// <summary>Los equipos que ve ADB; se usan los autorizados (pregunta 1: todos). Despierta si cambiaron.</summary>
    public void PonerEquipos(IReadOnlyList<DeviceInfo> equipos)
    {
        ArgumentNullException.ThrowIfNull(equipos);
        var listos = equipos.Where(d => d.State == DeviceState.Ready).ToArray();
        lock (_cerrojo)
        {
            if (listos.SequenceEqual(_equipos))
            {
                return;
            }

            _equipos = listos;
        }

        Despertar();
    }

    /// <summary>Revisa ya, sin esperar el intervalo.</summary>
    public void Despertar()
    {
        lock (_cerrojo)
        {
            _senal.TrySetResult();
        }
    }

    /// <summary>Revisa cada <see cref="Intervalo"/> o al despertar, hasta que se cancela.</summary>
    public async Task EjecutarAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            lock (_cerrojo)
            {
                if (_senal.Task.IsCompleted)
                {
                    _senal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                }
            }

            try
            {
                await RevisarAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }

            Task despierto;
            lock (_cerrojo)
            {
                despierto = _senal.Task;
            }

            await Task.WhenAny(Task.Delay(Intervalo, _tiempo, cancellationToken), despierto.WaitAsync(cancellationToken)).ConfigureAwait(false);
        }
    }

    /// <summary>Una revisión: lista cada equipo, crea lo que falta y quita lo propio que sobra (§2.3).</summary>
    public async Task RevisarAsync(CancellationToken cancellationToken)
    {
        int[] puertos;
        DeviceInfo[] equipos;
        PuertoEnEquipo[] propios;
        lock (_cerrojo)
        {
            puertos = _puertos;
            equipos = _equipos;
            _propios.RemoveWhere(p => !equipos.Any(e => e.Serial == p.Serial)); // ADB ya los perdió
            propios = [.. _propios];
        }

        var existentes = new Dictionary<string, IReadOnlyList<ReenvioInverso>>();
        var avisos = new Dictionary<int, List<string>>();
        foreach (var equipo in equipos)
        {
            try
            {
                existentes[equipo.Serial] = await _adb.ListarAsync(equipo.Serial, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                _registro($"localhost: no pude listar los reenvíos de {equipo.Nombre}: {e.Message}");
            }
        }

        var plan = PuertosCompartidos.Comparar(puertos, existentes, propios);
        var enConflicto = plan.Conflictos.Select(c => c.Donde).ToHashSet();
        var listos = plan.Adoptar.ToHashSet();
        listos.UnionWith(propios.Where(p =>
            existentes.ContainsKey(p.Serial) && puertos.Contains(p.Puerto) && !plan.Crear.Contains(p) && !enConflicto.Contains(p)));

        foreach (var c in plan.Conflictos)
        {
            Avisar(avisos, c.Donde.Puerto, $"{c.Donde.Puerto}: ya lo usa otra herramienta en el {NombreDe(equipos, c.Donde.Serial)}");
        }

        foreach (var crear in plan.Crear)
        {
            try
            {
                await _adb.CrearAsync(crear.Serial, crear.Puerto, cancellationToken).ConfigureAwait(false);
                listos.Add(crear);
                _registro($"localhost: compartí {crear.Puerto} con {NombreDe(equipos, crear.Serial)}.");
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                _registro($"localhost: {NombreDe(equipos, crear.Serial)} no dejó abrir {crear.Puerto}: {e.Message}");
                Avisar(avisos, crear.Puerto, $"{crear.Puerto}: el {NombreDe(equipos, crear.Serial)} no dejó abrir el puerto");
            }
        }

        var quitados = new List<PuertoEnEquipo>();
        foreach (var quitar in plan.Quitar)
        {
            try
            {
                await _adb.QuitarAsync(quitar.Serial, quitar.Puerto, cancellationToken).ConfigureAwait(false);
                quitados.Add(quitar);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                _registro($"localhost: no pude quitar {quitar.Puerto} de {NombreDe(equipos, quitar.Serial)}: {e.Message}");
            }
        }

        var estados = puertos
            .Select(p => new EstadoDePuerto(
                p,
                [.. equipos.Where(e => listos.Contains(new PuertoEnEquipo(e.Serial, p))).Select(e => e.Nombre)],
                avisos.TryGetValue(p, out var a) ? a : []))
            .ToList();

        var nuevos = propios.Where(p => !existentes.ContainsKey(p.Serial)).ToHashSet(); // no se pudo listar: se queda
        nuevos.UnionWith(listos);
        nuevos.UnionWith(plan.Quitar.Except(quitados)); // no se pudo quitar: se reintenta en la próxima revisión

        bool cambio;
        lock (_cerrojo)
        {
            _propios.Clear();
            _propios.UnionWith(nuevos.Where(p => _equipos.Any(e => e.Serial == p.Serial)));
            cambio = !Iguales(estados, _estados);
            _estados = estados;
        }

        if (cambio)
        {
            EstadosCambiados?.Invoke();
        }
    }

    /// <summary>Al salir: quita de los equipos los reenvíos propios (RF-E4.6). Los de otras herramientas no.</summary>
    public async Task QuitarLosPropiosAsync(CancellationToken cancellationToken)
    {
        PuertoEnEquipo[] propios;
        lock (_cerrojo)
        {
            propios = [.. _propios];
            _propios.Clear();
        }

        foreach (var p in propios)
        {
            try
            {
                await _adb.QuitarAsync(p.Serial, p.Puerto, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                _registro($"localhost: no pude quitar {p.Puerto} al salir: {e.Message}");
            }
        }
    }

    private static void Avisar(Dictionary<int, List<string>> avisos, int puerto, string aviso)
    {
        if (!avisos.TryGetValue(puerto, out var lista))
        {
            avisos[puerto] = lista = [];
        }

        lista.Add(aviso);
    }

    private static string NombreDe(DeviceInfo[] equipos, string serial) =>
        Array.Find(equipos, e => e.Serial == serial)?.Nombre ?? serial;

    private static string Lista(IReadOnlyList<string> nombres) =>
        nombres.Count == 1 ? nombres[0] : string.Join(", ", nombres.Take(nombres.Count - 1)) + " y " + nombres[^1];

    private static bool Iguales(IReadOnlyList<EstadoDePuerto> a, IReadOnlyList<EstadoDePuerto> b) =>
        a.Count == b.Count && a.Zip(b).All(x =>
            x.First.Puerto == x.Second.Puerto
            && x.First.Equipos.SequenceEqual(x.Second.Equipos)
            && x.First.Avisos.SequenceEqual(x.Second.Avisos));
}
