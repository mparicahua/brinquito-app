using System.Threading.Channels;
using Brinquito.Core.Modelo;
using Brinquito.Core.Protocolo;
using Brinquito.Core.Puertos;

namespace Brinquito.Core.Tests.Dobles;

/// <summary>
/// Canal en memoria con un agente falso detrás: contesta HOLA con LISTO y LATIDO con ECO, salvo que la prueba
/// pida otra cosa. Graba todo lo que la PC manda.
/// </summary>
internal sealed class AgenteEnMemoria : IDeviceChannel
{
    private readonly Channel<byte[]> _haciaLaPc = Channel.CreateUnbounded<byte[]>();
    private readonly ProtocolReader _lector = new();

    public List<Mensaje> Recibidos { get; } = [];

    /// <summary>Cómo contesta el saludo; <c>null</c> para no contestar.</summary>
    public Mensaje? RespuestaAlSaludo { get; set; } = new Listo(15, 1220, 2712);

    public bool ContestaLatidos { get; set; } = true;

    public bool FallaAlEnviar { get; set; }

    public bool Cerrado { get; private set; }

    public ValueTask SendAsync(ReadOnlyMemory<byte> data, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (FallaAlEnviar)
        {
            throw new IOException("cable desconectado");
        }

        lock (Recibidos)
        {
            _lector.Agregar(data.Span);
            while (_lector.TryLeer(out var m))
            {
                Recibidos.Add(m);
                switch (m)
                {
                    case Hola when RespuestaAlSaludo is not null:
                        Mandar(RespuestaAlSaludo);
                        break;
                    case Latido l when ContestaLatidos:
                        Mandar(new Eco(l.Marca, 1));
                        break;
                }
            }
        }

        return ValueTask.CompletedTask;
    }

    public async ValueTask<int> ReceiveAsync(Memory<byte> buffer, CancellationToken cancellationToken)
    {
        try
        {
            var bytes = await _haciaLaPc.Reader.ReadAsync(cancellationToken);
            bytes.CopyTo(buffer);
            return bytes.Length;
        }
        catch (ChannelClosedException)
        {
            return 0;
        }
    }

    public void Mandar(Mensaje m) => _haciaLaPc.Writer.TryWrite(ProtocolWriter.Escribir(m));

    public void MandarBytes(params byte[] bytes) => _haciaLaPc.Writer.TryWrite(bytes);

    /// <summary>Como desconectar el cable: la lectura devuelve 0.</summary>
    public void Cortar() => _haciaLaPc.Writer.TryComplete();

    public List<Mensaje> Copia()
    {
        lock (Recibidos)
        {
            return [.. Recibidos];
        }
    }

    public ValueTask DisposeAsync()
    {
        Cerrado = true;
        Cortar();
        return ValueTask.CompletedTask;
    }
}

/// <summary>Administrador de dispositivos con una lista fija y un agente en memoria.</summary>
internal sealed class DispositivosFalsos : IDeviceManager
{
    public List<DeviceInfo> Lista { get; } = [];

    public Queue<AgenteEnMemoria> Agentes { get; } = new();

    public Exception? FallaAlListar { get; set; }

    public int Arranques { get; private set; }

    public List<string> Iniciados { get; } = [];

    public Task<IReadOnlyList<DeviceInfo>> ListDevicesAsync(CancellationToken cancellationToken)
    {
        if (FallaAlListar is { } e)
        {
            return Task.FromException<IReadOnlyList<DeviceInfo>>(e);
        }

        lock (Lista)
        {
            return Task.FromResult<IReadOnlyList<DeviceInfo>>([.. Lista]);
        }
    }

    public Task<IDeviceChannel> StartAgentAsync(string serial, CancellationToken cancellationToken)
    {
        Arranques++;
        lock (Iniciados)
        {
            Iniciados.Add(serial);
        }

        return Task.FromResult<IDeviceChannel>(Agentes.Count > 0 ? Agentes.Dequeue() : new AgenteEnMemoria());
    }
}
