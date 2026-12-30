using Brinquito.Core.Protocolo;

namespace Brinquito.Core.Logica;

/// <summary>
/// Junta el movimiento del mouse y lo entrega en mensajes <c>MOVER</c> (RF-4.2, RF-4.3): como mucho un envío
/// cada 4 ms, con el multiplicador de velocidad aplicado y sin perder fracciones.
/// </summary>
/// <remarks>
/// Guarda la suma de todo el movimiento crudo y todo lo ya mandado; cada envío manda la diferencia entre
/// "crudo × velocidad" redondeado y lo mandado. Así no se acumula error por redondear cada movimiento.
/// </remarks>
public sealed class MotionCoalescer
{
    /// <summary>Ventana de agrupación (RF-4.2): hasta 250 envíos por segundo.</summary>
    public static readonly TimeSpan Ventana = TimeSpan.FromMilliseconds(4);

    public const double VelocidadMinima = 0.25;
    public const double VelocidadMaxima = 4;

    private readonly TimeProvider _tiempo;
    private double _velocidad = 1;
    private long _crudoX;
    private long _crudoY;
    private long _enviadoX;
    private long _enviadoY;
    private long? _ultimoEnvio;

    public MotionCoalescer(TimeProvider tiempo, double velocidad = 1)
    {
        ArgumentNullException.ThrowIfNull(tiempo);
        _tiempo = tiempo;
        Velocidad = velocidad;
    }

    /// <summary>Multiplicador de velocidad, de 0,25 a 4 (RF-4.3). Cambiarlo empieza a contar de nuevo.</summary>
    public double Velocidad
    {
        get => _velocidad;
        set
        {
            _velocidad = double.IsFinite(value) ? Math.Clamp(value, VelocidadMinima, VelocidadMaxima) : 1;
            Reiniciar();
        }
    }

    /// <summary>¿Hay movimiento que todavía no se mandó?</summary>
    public bool HayPendiente => Objetivo(_crudoX) != _enviadoX || Objetivo(_crudoY) != _enviadoY;

    /// <summary>
    /// Suma un movimiento crudo. Devuelve <c>true</c> si ya pasó la ventana desde el último envío y conviene
    /// llamar a <see cref="Tomar"/> ahora; si no, el que llama programa un envío para más tarde.
    /// </summary>
    public bool Agregar(int dx, int dy)
    {
        _crudoX += dx;
        _crudoY += dy;
        return HayPendiente
            && (_ultimoEnvio is not { } ultimo || _tiempo.GetElapsedTime(ultimo) >= Ventana);
    }

    /// <summary>Lo pendiente, en mensajes de 16 bits como máximo por eje (vacío si no hay nada).</summary>
    public IReadOnlyList<Mover> Tomar()
    {
        var dx = Objetivo(_crudoX) - _enviadoX;
        var dy = Objetivo(_crudoY) - _enviadoY;
        if (dx == 0 && dy == 0)
        {
            return [];
        }

        _enviadoX += dx;
        _enviadoY += dy;
        _ultimoEnvio = _tiempo.GetTimestamp();
        var mensajes = new List<Mover>();
        while (dx != 0 || dy != 0)
        {
            var x = (short)Math.Clamp(dx, short.MinValue, short.MaxValue);
            var y = (short)Math.Clamp(dy, short.MinValue, short.MaxValue);
            mensajes.Add(new Mover(x, y));
            dx -= x;
            dy -= y;
        }

        return mensajes;
    }

    /// <summary>Descarta lo pendiente (al entrar o salir del Modo dispositivo).</summary>
    public void Reiniciar()
    {
        _crudoX = _crudoY = _enviadoX = _enviadoY = 0;
        _ultimoEnvio = null;
    }

    private long Objetivo(long crudo) => (long)Math.Round(crudo * _velocidad, MidpointRounding.AwayFromZero);
}
