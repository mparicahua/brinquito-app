using Brinquito.Core.Logica;
using Brinquito.Core.Modelo;
using Brinquito.Core.Sesion;
using Brinquito.Core.Tests.Dobles;
using Microsoft.Extensions.Time.Testing;

namespace Brinquito.Core.Tests.Sesion;

/// <summary>Buscar el dispositivo, conectar y reconectar solo (RF-1, RF-7.5, RF-8.3).</summary>
public sealed class ConnectionSupervisorTests : IDisposable
{
    private readonly FakeTimeProvider _tiempo = new();
    private readonly DispositivosFalsos _dispositivos = new();
    private readonly EntradaFalsa _entrada = new();
    private readonly MouseLocalGrabador _mouse = new();
    private readonly BrinquitoController _controlador;
    private readonly ConnectionSupervisor _supervisor;
    private readonly List<EstadoDeConexion> _estados = [];
    private readonly CancellationTokenSource _parar;

    public ConnectionSupervisorTests()
    {
        _controlador = new BrinquitoController(_entrada, _mouse, EscritorioFijo.Uno1920x1080, _tiempo);
        _supervisor = new ConnectionSupervisor(_dispositivos, _controlador, _tiempo);
        _supervisor.EstadoCambiado += e =>
        {
            lock (_estados)
            {
                _estados.Add(e);
            }
        };
        _parar = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
    }

    public void Dispose()
    {
        _parar.Dispose();
        _controlador.Dispose();
    }

    private static DeviceInfo Poco(DeviceState estado = DeviceState.Ready, int? android = 15) => new("abc123", "POCO F5 Pro", android, estado);

    private Task EsperarEstado(EstadoConexion estado) => AgentSessionTests.Esperar(() => _supervisor.Estado.Estado == estado);

    [Fact]
    public async Task SinDispositivoDiceQueHayQueConectarlo()
    {
        var corrida = _supervisor.EjecutarAsync(_parar.Token);

        await EsperarEstado(EstadoConexion.SinDispositivo);
        Assert.Contains("USB", _supervisor.Estado.Mensaje, StringComparison.Ordinal);
        await _parar.CancelAsync();
        await corrida;
    }

    [Fact]
    public async Task NoAutorizadoPideAceptarElAviso() // RF-1.3
    {
        _dispositivos.Lista.Add(Poco(DeviceState.Unauthorized));
        var corrida = _supervisor.EjecutarAsync(_parar.Token);

        await EsperarEstado(EstadoConexion.NoAutorizado);
        Assert.Contains("Acepta el aviso", _supervisor.Estado.Mensaje, StringComparison.Ordinal);
        await _parar.CancelAsync();
        await corrida;
    }

    [Fact]
    public async Task UnAndroidAntiguoNoSeUsa() // RF-1.5
    {
        _dispositivos.Lista.Add(Poco(android: 9));
        var corrida = _supervisor.EjecutarAsync(_parar.Token);

        await EsperarEstado(EstadoConexion.AndroidAntiguo);
        Assert.Equal(0, _dispositivos.Arranques);
        await _parar.CancelAsync();
        await corrida;
    }

    [Fact]
    public async Task ConectaYDejaListoElControlador() // RF-1.4
    {
        _dispositivos.Lista.Add(Poco());
        var corrida = _supervisor.EjecutarAsync(_parar.Token);

        await EsperarEstado(EstadoConexion.Conectado);

        Assert.Equal(DeviceMode.Ready, _controlador.Modo);
        Assert.NotNull(_supervisor.SesionActual);
        Assert.Contains("POCO F5 Pro", _supervisor.Estado.Mensaje, StringComparison.Ordinal);
        await _parar.CancelAsync();
        await corrida;
    }

    [Fact]
    public async Task SiSeCortaElCableLiberaElMouseYReconectaSolo() // RF-7.1, RF-7.5
    {
        var primero = new AgenteEnMemoria();
        _dispositivos.Agentes.Enqueue(primero);
        _dispositivos.Lista.Add(Poco());
        var corrida = _supervisor.EjecutarAsync(_parar.Token);
        await EsperarEstado(EstadoConexion.Conectado);
        _entrada.Mover(40, 0, 1919, 500, _tiempo.GetTimestamp());
        Assert.Equal(DeviceMode.OnDevice, _controlador.Modo);

        primero.Cortar();
        await EsperarEstado(EstadoConexion.Error);
        Assert.Equal(DeviceMode.NoDevice, _controlador.Modo);
        Assert.Contains("liberar", _mouse.Ordenes);

        _tiempo.Advance(ConnectionSupervisor.Espera);
        await EsperarEstado(EstadoConexion.Conectado);
        Assert.Equal(2, _dispositivos.Arranques);
        Assert.Equal(DeviceMode.Ready, _controlador.Modo); // no salta solo al reconectar (RF-7.5)
        await _parar.CancelAsync();
        await corrida;
    }

    [Fact]
    public async Task UnErrorDeAdbSeMuestraYSeReintenta()
    {
        _dispositivos.FallaAlListar = new InvalidOperationException("No encontré adb.exe.");
        var corrida = _supervisor.EjecutarAsync(_parar.Token);

        await EsperarEstado(EstadoConexion.Error);
        Assert.Equal("No encontré adb.exe.", _supervisor.Estado.Mensaje);

        _dispositivos.FallaAlListar = null;
        _dispositivos.Lista.Add(Poco());
        _tiempo.Advance(ConnectionSupervisor.Espera);
        await EsperarEstado(EstadoConexion.Conectado);
        await _parar.CancelAsync();
        await corrida;
    }

    [Fact]
    public async Task UnErrorDelAgenteAlSaludarSeMuestra()
    {
        _dispositivos.Agentes.Enqueue(new AgenteEnMemoria { RespuestaAlSaludo = new Brinquito.Core.Protocolo.ErrorAgente(Brinquito.Core.Protocolo.CodigoError.SinMouseVirtual) });
        _dispositivos.Lista.Add(Poco());
        var corrida = _supervisor.EjecutarAsync(_parar.Token);

        await EsperarEstado(EstadoConexion.Error);
        Assert.Contains("mouse virtual", _supervisor.Estado.Mensaje, StringComparison.Ordinal);
        await _parar.CancelAsync();
        await corrida;
    }
}
