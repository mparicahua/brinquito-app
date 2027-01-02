using System.Globalization;

namespace Brinquito.Core.Logica;

/// <summary>
/// Avisa en el registro si el hilo de la interfaz deja de responder. Ese hilo recibe el mouse y el teclado (Raw Input
/// y los ganchos) y abre el menú del icono: si se traba, no se puede saltar ni abrir el menú, y antes el registro no
/// decía nada. Un hilo aparte llama a <see cref="Revisar"/> cada segundo y le manda a la interfaz un latido; la
/// interfaz contesta con <see cref="Latido"/>.
/// </summary>
public sealed class VigiaDeInterfaz
{
    /// <summary>Un latido sin contestar por más de esto es una interfaz trabada.</summary>
    public static readonly TimeSpan Limite = TimeSpan.FromSeconds(3);

    private readonly TimeProvider _tiempo;
    private readonly Lock _cerrojo = new();
    private long? _pedidoEn;
    private bool _avisado;
    private volatile string _paso = "arranque";

    public VigiaDeInterfaz(TimeProvider tiempo)
    {
        ArgumentNullException.ThrowIfNull(tiempo);
        _tiempo = tiempo;
    }

    /// <summary>Lo último que empezó a hacer la interfaz; sale en el aviso para saber dónde se quedó.</summary>
    public string Paso
    {
        get => _paso;
        set => _paso = value;
    }

    /// <summary>
    /// Desde el hilo aparte. Dice si hay que mandarle un latido a la interfaz (no hay otro pendiente) y, una sola vez
    /// por cada traba, el aviso para el registro.
    /// </summary>
    public (bool MandarLatido, string? Aviso) Revisar()
    {
        lock (_cerrojo)
        {
            var ahora = _tiempo.GetTimestamp();
            if (_pedidoEn is not { } pedido)
            {
                _pedidoEn = ahora;
                return (true, null);
            }

            var espera = _tiempo.GetElapsedTime(pedido, ahora);
            if (espera < Limite || _avisado)
            {
                return (false, null);
            }

            _avisado = true;
            return (false, $"La interfaz no responde desde hace {Segundos(espera)} s (último paso: {_paso}).");
        }
    }

    /// <summary>Desde la interfaz, al recibir el latido. Si estaba trabada, devuelve el aviso de que volvió.</summary>
    public string? Latido()
    {
        lock (_cerrojo)
        {
            if (_pedidoEn is not { } pedido)
            {
                return null;
            }

            var espera = _tiempo.GetElapsedTime(pedido);
            _pedidoEn = null;
            if (!_avisado)
            {
                return null;
            }

            _avisado = false;
            return $"La interfaz volvió a responder después de {Segundos(espera)} s.";
        }
    }

    private static string Segundos(TimeSpan espera) => espera.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture);
}
