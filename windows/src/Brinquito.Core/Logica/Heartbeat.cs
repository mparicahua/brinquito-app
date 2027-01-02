using Brinquito.Core.Protocolo;

namespace Brinquito.Core.Logica;

/// <summary>
/// Latido con el agente (RNF-3, RF-7.2): un <c>LATIDO</c> cada 250 ms; si no vuelve ningún <c>ECO</c> en 1 s,
/// el canal se da por perdido. Con los ecos mide la latencia de ida y vuelta (T5.3).
/// </summary>
public sealed class Heartbeat
{
    public static readonly TimeSpan Intervalo = TimeSpan.FromMilliseconds(250);
    public static readonly TimeSpan Limite = TimeSpan.FromSeconds(1);

    private readonly TimeProvider _tiempo;
    private readonly long _origen;
    private long _ultimaRespuesta;
    private long _ultimaIdaYVuelta = -1;

    public Heartbeat(TimeProvider tiempo)
    {
        ArgumentNullException.ThrowIfNull(tiempo);
        _tiempo = tiempo;
        _origen = tiempo.GetTimestamp();
        _ultimaRespuesta = _origen;
    }

    /// <summary>Latencia de ida y vuelta de cada latido.</summary>
    public LatencyStats IdaYVuelta { get; } = new();

    /// <summary>
    /// Ida y vuelta del último latido, o <c>null</c> si todavía no hay. Lo usa el freno de la copia de archivos
    /// (hito 4, R-A2).
    /// </summary>
    public TimeSpan? UltimaIdaYVuelta => Interlocked.Read(ref _ultimaIdaYVuelta) is var t and >= 0 ? TimeSpan.FromTicks(t) : null;

    /// <summary>¿Pasó más de 1 s sin respuesta del agente?</summary>
    public bool Perdido => _tiempo.GetElapsedTime(Interlocked.Read(ref _ultimaRespuesta)) > Limite;

    /// <summary>Un latido con la hora actual en µs.</summary>
    public Latido CrearLatido() => new(Micros());

    /// <summary>Anota la respuesta del agente y la latencia.</summary>
    public void RecibirEco(Eco eco)
    {
        ArgumentNullException.ThrowIfNull(eco);
        var ahora = Micros();
        Interlocked.Exchange(ref _ultimaRespuesta, _tiempo.GetTimestamp());
        if (eco.Marca <= ahora)
        {
            var idaYVuelta = TimeSpan.FromMicroseconds(ahora - eco.Marca);
            IdaYVuelta.Agregar(idaYVuelta);
            Interlocked.Exchange(ref _ultimaIdaYVuelta, idaYVuelta.Ticks);
        }
    }

    private ulong Micros() => (ulong)(_tiempo.GetElapsedTime(_origen).Ticks / 10);
}
