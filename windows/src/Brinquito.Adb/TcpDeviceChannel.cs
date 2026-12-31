using System.Net;
using System.Net.Sockets;
using Brinquito.Core.Puertos;

namespace Brinquito.Adb;

/// <summary>
/// Canal de bytes con el agente por un socket TCP a <c>127.0.0.1</c>, el extremo de <c>adb forward</c>
/// (ADR 0005). Usa <c>NoDelay</c> para que Windows no retenga los mensajes pequeños (design.md §6).
/// </summary>
public sealed class TcpDeviceChannel : IDeviceChannel
{
    private readonly Socket _socket;
    private readonly Func<ValueTask>? _alCerrar;
    private int _cerrado;

    private TcpDeviceChannel(Socket socket, Func<ValueTask>? alCerrar)
    {
        _socket = socket;
        _alCerrar = alCerrar;
    }

    /// <summary>Se conecta a <c>127.0.0.1:<paramref name="puerto"/></c>.</summary>
    /// <param name="alCerrar">Qué hacer al cerrar (por ejemplo, detener el agente y quitar el forward).</param>
    public static async Task<TcpDeviceChannel> ConectarAsync(int puerto, Func<ValueTask>? alCerrar, CancellationToken cancellationToken)
    {
        var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        try
        {
            await socket.ConnectAsync(new IPEndPoint(IPAddress.Loopback, puerto), cancellationToken).ConfigureAwait(false);
            return new TcpDeviceChannel(socket, alCerrar);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    public async ValueTask SendAsync(ReadOnlyMemory<byte> data, CancellationToken cancellationToken)
    {
        while (!data.IsEmpty)
        {
            var enviados = await _socket.SendAsync(data, SocketFlags.None, cancellationToken).ConfigureAwait(false);
            data = data[enviados..];
        }
    }

    public async ValueTask<int> ReceiveAsync(Memory<byte> buffer, CancellationToken cancellationToken)
    {
        try
        {
            return await _socket.ReceiveAsync(buffer, SocketFlags.None, cancellationToken).ConfigureAwait(false);
        }
        catch (SocketException e) when (e.SocketErrorCode is SocketError.ConnectionReset or SocketError.ConnectionAborted)
        {
            return 0;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _cerrado, 1) == 1)
        {
            return;
        }

        try
        {
            _socket.Shutdown(SocketShutdown.Both);
        }
        catch (SocketException)
        {
            // ya estaba cortado
        }

        _socket.Dispose();
        if (_alCerrar is not null)
        {
            await _alCerrar().ConfigureAwait(false);
        }
    }
}
