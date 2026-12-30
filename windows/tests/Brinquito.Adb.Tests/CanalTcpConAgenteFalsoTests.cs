using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Brinquito.Core.Protocolo;
using Brinquito.Core.Sesion;

namespace Brinquito.Adb.Tests;

/// <summary>
/// T3.3: el canal TCP y la sesión contra un agente falso en un socket de verdad, sin ADB: saludo, envío,
/// versión distinta y corte del socket en menos de 500 ms (RF-7.1).
/// </summary>
public sealed class CanalTcpConAgenteFalsoTests : IAsyncDisposable
{
    private readonly TcpListener _servidor = new(IPAddress.Loopback, 0);
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;
    private Socket? _agente;
    private bool _cerroElCanal;

    public CanalTcpConAgenteFalsoTests() => _servidor.Start();

    public async ValueTask DisposeAsync()
    {
        _agente?.Dispose();
        _servidor.Dispose();
        await Task.CompletedTask;
    }

    private int Puerto => ((IPEndPoint)_servidor.LocalEndpoint).Port;

    private async Task<(TcpDeviceChannel Canal, Socket Agente)> ConectarAsync()
    {
        var aceptar = _servidor.AcceptSocketAsync(_ct).AsTask();
        var canal = await TcpDeviceChannel.ConectarAsync(Puerto, () =>
        {
            _cerroElCanal = true;
            return ValueTask.CompletedTask;
        }, _ct);
        _agente = await aceptar;
        return (canal, _agente);
    }

    private async Task<Mensaje> LeerAsync(Socket agente, ProtocolReader lector)
    {
        var buffer = new byte[64];
        while (true)
        {
            if (lector.TryLeer(out var m))
            {
                return m;
            }

            var n = await agente.ReceiveAsync(buffer, _ct);
            Assert.NotEqual(0, n);
            lector.Agregar(buffer.AsSpan(0, n));
        }
    }

    [Fact]
    public async Task SaludaMandaMovimientosYDetectaElCorteEnMenosDe500Ms()
    {
        var (canal, agente) = await ConectarAsync();
        await using var _ = canal;
        var sesion = new AgentSession(canal, TimeProvider.System);
        var lector = new ProtocolReader();

        var saludo = sesion.SaludarAsync(TimeSpan.FromSeconds(3), _ct);
        Assert.Equal(new Hola(ProtocolVersion.Actual), await LeerAsync(agente, lector));
        await agente.SendAsync(ProtocolWriter.Escribir(new Listo(15, 0, 0)), _ct);
        Assert.Equal(new Listo(15, 0, 0), await saludo);

        var ejecucion = sesion.EjecutarAsync(_ct);
        sesion.Enviar(new Mover(7, -7));
        Mensaje recibido;
        do
        {
            recibido = await LeerAsync(agente, lector);
        }
        while (recibido is Latido);

        Assert.Equal(new Mover(7, -7), recibido);

        var reloj = Stopwatch.StartNew();
        agente.Shutdown(SocketShutdown.Both);
        agente.Close();
        var motivo = await ejecucion.WaitAsync(TimeSpan.FromSeconds(5), _ct);
        Assert.True(reloj.Elapsed < TimeSpan.FromMilliseconds(500), $"Tardó {reloj.ElapsedMilliseconds} ms");
        Assert.False(string.IsNullOrWhiteSpace(motivo));
    }

    [Fact]
    public async Task UnaVersionDistintaSeInformaComoError()
    {
        var (canal, agente) = await ConectarAsync();
        await using var _ = canal;
        var sesion = new AgentSession(canal, TimeProvider.System);

        var saludo = sesion.SaludarAsync(TimeSpan.FromSeconds(3), _ct);
        await LeerAsync(agente, new ProtocolReader());
        await agente.SendAsync(ProtocolWriter.Escribir(new ErrorAgente(CodigoError.VersionDistinta)), _ct);

        var e = await Assert.ThrowsAsync<AgentException>(() => saludo);
        Assert.Equal(CodigoError.VersionDistinta, e.Codigo);
    }

    [Fact]
    public async Task MandaMensajesGrandesCompletosYCierraUnaSolaVez()
    {
        var (canal, agente) = await ConectarAsync();
        var datos = Enumerable.Range(0, 200_000).Select(i => (byte)i).ToArray();

        var envio = canal.SendAsync(datos, _ct).AsTask();
        var recibido = new List<byte>();
        var buffer = new byte[65536];
        while (recibido.Count < datos.Length)
        {
            var n = await agente.ReceiveAsync(buffer, _ct);
            recibido.AddRange(buffer.AsSpan(0, n).ToArray());
        }

        await envio;
        Assert.Equal(datos, recibido);

        await canal.DisposeAsync();
        await canal.DisposeAsync();
        Assert.True(_cerroElCanal);
    }

    [Fact]
    public async Task SiNadieEscuchaLaConexionFalla()
    {
        var puerto = Puerto;
        _servidor.Stop();

        await Assert.ThrowsAnyAsync<SocketException>(() => TcpDeviceChannel.ConectarAsync(puerto, null, _ct));
    }
}
