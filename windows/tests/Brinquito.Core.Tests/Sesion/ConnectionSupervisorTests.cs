using Brinquito.Core.Equipos;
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
    private readonly BordesPorEquipo _bordes = new(JumpEdge.Right);
    private readonly ConnectionSupervisor _supervisor;
    private readonly List<EstadoDeConexion> _estados = [];
    private readonly CancellationTokenSource _parar;

    public ConnectionSupervisorTests()
    {
        _controlador = new BrinquitoController(_entrada, _mouse, EscritorioFijo.Uno1920x1080, _tiempo);
        _supervisor = new ConnectionSupervisor(_dispositivos, _controlador, _tiempo, _bordes);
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

    /// <summary>Pasos cortos de reloj, para que el latido siga contestado mientras avanza el tiempo.</summary>
    private static readonly TimeSpan Paso = TimeSpan.FromMilliseconds(250);

    private static DeviceInfo Tablet() => new("tab789", "SM-X520", 14, DeviceState.Ready, "Galaxy Tab S10 FE");

    private void Agregar(DeviceInfo equipo)
    {
        lock (_dispositivos.Lista)
        {
            _dispositivos.Lista.Add(equipo);
        }
    }

    private void Quitar(string serial)
    {
        lock (_dispositivos.Lista)
        {
            _dispositivos.Lista.RemoveAll(d => d.Serial == serial);
        }
    }

    [Fact]
    public async Task ConVariosSinRecordadoUsaElPrimeroYDiceQueSePuedeCambiar() // RF-E2.6
    {
        Agregar(Poco());
        Agregar(Tablet());
        var corrida = _supervisor.EjecutarAsync(_parar.Token);

        await EsperarEstado(EstadoConexion.Conectado);

        Assert.Equal(["abc123"], _dispositivos.Iniciados);
        Assert.Equal("abc123", _supervisor.SerialActivo);
        Assert.Contains("Equipos", _supervisor.Estado.Mensaje, StringComparison.Ordinal);
        Assert.Null(_supervisor.EquipoRecordado); // elegir a mano es lo que cuenta (RF-E2.3)
        await _parar.CancelAsync();
        await corrida;
    }

    [Fact]
    public async Task UsaElEquipoRecordado() // RF-E2.4
    {
        Agregar(Poco());
        Agregar(Tablet());
        _supervisor.Recordar("tab789", "Galaxy Tab S10 FE");
        var corrida = _supervisor.EjecutarAsync(_parar.Token);

        await EsperarEstado(EstadoConexion.Conectado);

        Assert.Equal(["tab789"], _dispositivos.Iniciados);
        Assert.Contains("Galaxy Tab S10 FE", _supervisor.Estado.Mensaje, StringComparison.Ordinal);
        Assert.DoesNotContain("Equipos", _supervisor.Estado.Mensaje, StringComparison.Ordinal);
        await _parar.CancelAsync();
        await corrida;
    }

    [Fact]
    public async Task SiElRecordadoNoEstaUsaElOtroYNoLeQuitaElMouseAlVolver() // RF-E2.5, pregunta 2
    {
        Agregar(Tablet());
        _supervisor.Recordar("abc123", "POCO F5 Pro");
        var corrida = _supervisor.EjecutarAsync(_parar.Token);

        await EsperarEstado(EstadoConexion.Conectado);
        Assert.Contains("POCO F5 Pro no está conectado; usando Galaxy Tab S10 FE", _supervisor.Estado.Mensaje, StringComparison.Ordinal);
        Assert.Equal("abc123", _supervisor.EquipoRecordado);

        Agregar(Poco());
        await AgentSessionTests.Esperar(() =>
        {
            _tiempo.Advance(Paso);
            return _supervisor.Equipos.Count == 2;
        });
        for (var i = 0; i < 12; i++)
        {
            _tiempo.Advance(Paso);
            await Task.Delay(10, TestContext.Current.CancellationToken);
        }

        Assert.Equal(["tab789"], _dispositivos.Iniciados);
        Assert.Equal("tab789", _supervisor.SerialActivo);
        await _parar.CancelAsync();
        await corrida;
    }

    [Fact]
    public async Task CambiarDeEquipoLiberaElMouseYConectaElOtroSinEsperar() // RF-E2.1, RF-E2.7
    {
        var primero = new AgenteEnMemoria();
        _dispositivos.Agentes.Enqueue(primero);
        Agregar(Poco());
        Agregar(Tablet());
        var corrida = _supervisor.EjecutarAsync(_parar.Token);
        await EsperarEstado(EstadoConexion.Conectado);
        _entrada.Mover(40, 0, 1919, 500, _tiempo.GetTimestamp());
        Assert.Equal(DeviceMode.OnDevice, _controlador.Modo);

        _supervisor.CambiarEquipo("tab789");

        await AgentSessionTests.Esperar(() => _supervisor.SerialActivo == "tab789" && _supervisor.Estado.Estado == EstadoConexion.Conectado);
        Assert.Contains("liberar", _mouse.Ordenes);
        Assert.Equal(["abc123", "tab789"], _dispositivos.Iniciados);
        Assert.Equal("tab789", _supervisor.EquipoRecordado);
        Assert.Equal("Galaxy Tab S10 FE", _supervisor.NombreDelRecordado);
        Assert.DoesNotContain(_estados.ToArray(), e => e.Estado == EstadoConexion.Error);
        await _parar.CancelAsync();
        await corrida;
    }

    [Fact]
    public async Task CambiarAlMismoEquipoNoHaceNada() // RF-E2.2
    {
        Agregar(Poco());
        var corrida = _supervisor.EjecutarAsync(_parar.Token);
        await EsperarEstado(EstadoConexion.Conectado);

        _supervisor.CambiarEquipo("abc123");
        await Task.Delay(50, TestContext.Current.CancellationToken);

        Assert.Equal(1, _dispositivos.Arranques);
        Assert.Equal("abc123", _supervisor.EquipoRecordado);
        await _parar.CancelAsync();
        await corrida;
    }

    [Fact]
    public async Task CambiarAntesDeConectarQuedaRecordado()
    {
        Agregar(Poco());
        Agregar(Tablet());
        _supervisor.CambiarEquipo("tab789");
        var corrida = _supervisor.EjecutarAsync(_parar.Token);

        await EsperarEstado(EstadoConexion.Conectado);

        Assert.Equal(["tab789"], _dispositivos.Iniciados);
        await _parar.CancelAsync();
        await corrida;
    }

    [Fact]
    public async Task PublicaLaListaSinOfflineYLaActualizaConectado() // RF-E1.1, RF-E1.5, RF-E1.8
    {
        var listas = new List<IReadOnlyList<DeviceInfo>>();
        _supervisor.EquiposCambiados += l =>
        {
            lock (listas)
            {
                listas.Add(l);
            }
        };
        Agregar(new DeviceInfo("127.0.0.1:5037", "127.0.0.1:5037", null, DeviceState.Offline));
        Agregar(Poco());
        var corrida = _supervisor.EjecutarAsync(_parar.Token);
        await EsperarEstado(EstadoConexion.Conectado);
        await AgentSessionTests.Esperar(() => _supervisor.Equipos.Count == 1);

        Agregar(Tablet());
        await AgentSessionTests.Esperar(() =>
        {
            _tiempo.Advance(Paso);
            return _supervisor.Equipos.Count == 2;
        });

        Assert.Equal(["abc123", "tab789"], _supervisor.Equipos.Select(d => d.Serial));
        lock (listas)
        {
            Assert.DoesNotContain(listas, l => l.Any(d => d.State == DeviceState.Offline));
        }

        Quitar("tab789");
        await AgentSessionTests.Esperar(() =>
        {
            _tiempo.Advance(Paso);
            return _supervisor.Equipos.Count == 1;
        });
        await _parar.CancelAsync();
        await corrida;
    }

    [Fact]
    public async Task AplicaElBordeDelEquipoAlConectar() // RF-E3.2
    {
        _bordes.Poner("tab789", JumpEdge.Left);
        Agregar(Poco());
        Agregar(Tablet());
        var corrida = _supervisor.EjecutarAsync(_parar.Token);
        await EsperarEstado(EstadoConexion.Conectado);
        Assert.Equal(JumpEdge.Right, _controlador.Borde);

        _supervisor.CambiarEquipo("tab789");
        await AgentSessionTests.Esperar(() => _supervisor.SerialActivo == "tab789" && _supervisor.Estado.Estado == EstadoConexion.Conectado);

        Assert.Equal(JumpEdge.Left, _controlador.Borde);
        await _parar.CancelAsync();
        await corrida;
    }
}
