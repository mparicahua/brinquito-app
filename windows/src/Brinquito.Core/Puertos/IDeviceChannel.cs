namespace Brinquito.Core.Puertos;

/// <summary>
/// Canal de bytes con el agente. Solo mueve bytes: el protocolo (design.md §6) lo arma y lo lee el núcleo,
/// así se prueba sin ADB. Lo implementa el adaptador ADB con un socket TCP a <c>adb forward</c> (ADR 0005).
/// </summary>
public interface IDeviceChannel : IAsyncDisposable
{
    /// <summary>Manda los bytes tal cual, sin retenerlos (el socket usa NoDelay).</summary>
    ValueTask SendAsync(ReadOnlyMemory<byte> data, CancellationToken cancellationToken);

    /// <summary>
    /// Lee lo que haya llegado. Devuelve 0 cuando el agente cerró el canal (RF-7.1).
    /// Puede devolver un mensaje partido o varios pegados: el lector del protocolo lo resuelve.
    /// </summary>
    ValueTask<int> ReceiveAsync(Memory<byte> buffer, CancellationToken cancellationToken);
}
