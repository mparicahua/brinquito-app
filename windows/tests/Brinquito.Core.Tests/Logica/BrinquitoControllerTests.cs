using Brinquito.Core.Logica;
using Brinquito.Core.Modelo;
using Brinquito.Core.Protocolo;
using Brinquito.Core.Puertos;
using Brinquito.Core.Tests.Dobles;
using Microsoft.Extensions.Time.Testing;

namespace Brinquito.Core.Tests.Logica;

/// <summary>El núcleo completo con dobles: salto, movimiento, botones, rueda y vuelta (RF-3 a RF-7).</summary>
public sealed class BrinquitoControllerTests : IDisposable
{
    private readonly FakeTimeProvider _tiempo = new();
    private readonly EntradaFalsa _entrada = new();
    private readonly MouseLocalGrabador _mouse = new();
    private readonly AgenteGrabador _agente = new();
    private readonly BrinquitoController _c;
    private readonly List<DeviceMode> _modos = [];

    public BrinquitoControllerTests()
    {
        _c = new BrinquitoController(_entrada, _mouse, EscritorioFijo.Uno1920x1080, _tiempo);
        _c.ModoCambiado += _modos.Add;
    }

    public void Dispose() => _c.Dispose();

    private void Empujar(int dx = 40) => _entrada.Mover(dx, 0, 1919, 500, _tiempo.GetTimestamp());

    private void Saltar()
    {
        _c.ConectarAgente(_agente);
        Empujar();
        _agente.Mensajes.Clear();
        _mouse.Ordenes.Clear();
    }

    [Fact]
    public void SinAgenteEmpujarElBordeNoHaceNada()
    {
        Empujar();

        Assert.Equal(DeviceMode.NoDevice, _c.Modo);
        Assert.Empty(_mouse.Ordenes);
    }

    [Fact]
    public void EmpujarElBordeLlevaElMouseAlDispositivo() // RF-3.1, RF-3.4
    {
        _c.ConectarAgente(_agente);

        Empujar();

        Assert.Equal(DeviceMode.OnDevice, _c.Modo);
        Assert.Equal(["capturar"], _mouse.Ordenes);
        Assert.Equal<Mensaje>([new Mover(1, 0), new Mover(-1, 0), new Teclado(true)], _agente.Mensajes);
        Assert.Equal([DeviceMode.Ready, DeviceMode.OnDevice], _modos);
        Assert.True(_c.Teclado.Capturado);
    }

    [Fact]
    public void ElMovimientoEnElDispositivoSeMandaYElExtraEsperaLaVentana() // RF-4.1, RF-4.2
    {
        Saltar();

        _entrada.Mover(5, 3, 1919, 500, 0);
        _entrada.Mover(2, 0, 1919, 500, 0);
        Assert.Equal<Mensaje>([new Mover(5, 3)], _agente.Mensajes);

        _tiempo.Advance(MotionCoalescer.Ventana);
        Assert.Equal<Mensaje>([new Mover(5, 3), new Mover(2, 0)], _agente.Mensajes);
    }

    [Fact]
    public void LaVelocidadMultiplicaElMovimiento() // RF-4.3
    {
        _c.Velocidad = 2;
        Saltar();

        _entrada.Mover(5, -3, 1919, 500, 0);

        Assert.Equal(2, _c.Velocidad);
        Assert.Equal<Mensaje>([new Mover(10, -6)], _agente.Mensajes);
    }

    [Fact]
    public void LosBotonesSeMandanDespuesDelMovimientoPendiente() // RF-5.1
    {
        Saltar();
        _entrada.Mover(1, 0, 1919, 500, 0);
        _entrada.Mover(4, 0, 1919, 500, 0);

        _entrada.Botones(MouseButtons.Left);

        Assert.Equal<Mensaje>([new Mover(1, 0), new Mover(4, 0), new Botones(MouseButtons.Left)], _agente.Mensajes);
    }

    [Fact]
    public void LaRuedaSeMandaYSeParteSiEsGrande() // RF-5.3
    {
        Saltar();

        _entrada.Rueda(3);
        _entrada.Rueda(-200);

        Assert.Equal<Mensaje>([new Rueda(3), new Rueda(-128), new Rueda(-72)], _agente.Mensajes);
    }

    [Fact]
    public void EnLaPcLosBotonesYLaRuedaNoSeMandan()
    {
        _c.ConectarAgente(_agente);

        _entrada.Botones(MouseButtons.Right);
        _entrada.Rueda(1);

        Assert.Empty(_agente.Mensajes);
    }

    [Fact]
    public void ConUnBotonPresionadoEnLaPcNoSalta() // RF-3.3
    {
        _c.ConectarAgente(_agente);
        _entrada.Botones(MouseButtons.Left);

        Empujar(100);

        Assert.Equal(DeviceMode.Ready, _c.Modo);
    }

    [Fact]
    public void CtrlDerechoTraeElMouseDeVuelta() // RF-6
    {
        Saltar();

        _entrada.Regreso();

        Assert.Equal(DeviceMode.Ready, _c.Modo);
        Assert.Equal(["liberar", "mover 1919,500"], _mouse.Ordenes);
        Assert.Equal<Mensaje>([new Botones(MouseButtons.None), Teclas.Vacio, new Teclado(false)], _agente.Mensajes);
        Assert.False(_c.Teclado.Capturado);
    }

    [Fact]
    public void LasTeclasSeMandanSoloEnElDispositivo() // RF-9.1
    {
        _c.ConectarAgente(_agente);
        _entrada.Teclas(new Teclas(0, 0x04));
        Assert.Empty(_agente.Mensajes);

        Saltar();
        _entrada.Teclas(new Teclas(0, 0x04));

        Assert.Equal<Mensaje>([new Teclas(0, 0x04)], _agente.Mensajes);
    }

    [Fact]
    public void ElMovimientoPendienteSaleAntesQueLaTecla()
    {
        Saltar();
        _entrada.Mover(1, 0, 0, 0, _tiempo.GetTimestamp());
        _entrada.Mover(2, 0, 0, 0, _tiempo.GetTimestamp());

        _entrada.Teclas(new Teclas(0b10));

        Assert.IsType<Teclas>(_agente.Mensajes[^1]);
        Assert.IsType<Mover>(_agente.Mensajes[^2]);
    }

    [Fact]
    public void AlPerderElCanalSeLiberaElTeclado() // RF-7.1
    {
        Saltar();

        _c.DesconectarAgente();

        Assert.False(_c.Teclado.Capturado);
    }

    [Fact]
    public void UsaElKeyRouterQueSeLePasa()
    {
        var router = new KeyRouter();
        using var c = new BrinquitoController(new EntradaFalsa(), new MouseLocalGrabador(), EscritorioFijo.Uno1920x1080, _tiempo, router);

        Assert.Same(router, c.Teclado);
    }

    [Fact]
    public void AlVolverNoQuedaMovimientoPendienteNiEmpujeViejo()
    {
        Saltar();
        _entrada.Mover(1, 0, 1919, 500, 0);
        _entrada.Mover(9, 0, 1919, 500, 0);
        _entrada.Regreso();
        _agente.Mensajes.Clear();

        _tiempo.Advance(MotionCoalescer.Ventana);
        Empujar(20);

        Assert.Empty(_agente.Mensajes);
        Assert.Equal(DeviceMode.Ready, _c.Modo);
    }

    [Fact]
    public void BloquearLaSesionTraeElMouseDeVuelta() // RF-7.4
    {
        Saltar();

        _entrada.Bloqueo();

        Assert.Equal("liberar", _mouse.Ordenes[0]);
    }

    [Fact]
    public void PerderElAgenteLiberaElMouseAunqueLiberarFalle() // RF-7.1
    {
        Saltar();
        _mouse.Falla = true;

        _c.DesconectarAgente();

        Assert.Equal(DeviceMode.NoDevice, _c.Modo);
        Assert.Equal(["liberar", "mover 1919,500"], _mouse.Ordenes);
    }

    [Fact]
    public void PausarDesactivaElSaltoYReanudarLoActiva()
    {
        _c.ConectarAgente(_agente);

        _c.Pausar();
        Empujar();
        Assert.Equal(DeviceMode.Paused, _c.Modo);

        _c.Reanudar();
        Empujar();
        Assert.Equal(DeviceMode.OnDevice, _c.Modo);
    }

    [Fact]
    public void ElBordeSePuedeCambiar() // RF-2.1
    {
        _c.Borde = JumpEdge.Left;
        _c.ConectarAgente(_agente);

        Empujar();
        Assert.Equal(DeviceMode.Ready, _c.Modo);
        _entrada.Mover(-40, 0, 0, 500, 0);
        Assert.Equal(DeviceMode.OnDevice, _c.Modo);
        Assert.Equal(JumpEdge.Left, _c.Borde);
    }

    [Fact]
    public void AlCerrarDevuelveElMouseYDejaDeEscuchar() // RF-7.3
    {
        Saltar();

        _c.Dispose();
        _entrada.Rueda(1);
        _c.DesconectarAgente();

        Assert.Equal(["liberar", "mover 1919,500"], _mouse.Ordenes);
        Assert.False(_entrada.TieneSuscriptores);
    }

    [Fact]
    public void LoCopiadoEnLaPcLlegaAlCelularAntesDelTeclado() // RF-14.1
    {
        var local = new PortapapelesLocalFalso();
        using var c = new BrinquitoController(_entrada, _mouse, EscritorioFijo.Uno1920x1080, _tiempo, portapapeles: local);
        c.ConectarAgente(_agente);
        local.Copiar("Hola\r\nmundo");

        Empujar();

        Assert.Equal<Mensaje>([new Mover(1, 0), new Mover(-1, 0), Portapapeles.ConTexto("Hola\nmundo"), new Teclado(true)], _agente.Mensajes);
    }

    [Fact]
    public void AlVolverConLaTeclaPideElPortapapelesYLoEscribeEnWindows() // RF-14.2
    {
        var local = new PortapapelesLocalFalso();
        using var c = new BrinquitoController(_entrada, _mouse, EscritorioFijo.Uno1920x1080, _tiempo, portapapeles: local);
        c.ConectarAgente(_agente);
        Empujar();
        _agente.Mensajes.Clear();

        _entrada.Regreso();
        c.RecibirPortapapeles(Portapapeles.ConTexto("del celular"));

        Assert.Equal(PedirPortapapeles.Instancia, _agente.Mensajes[^1]);
        Assert.Equal(["del celular"], local.Escritos);
    }

    [Fact]
    public void LoQueVinoDelCelularNoVuelveAlCelularEnElSiguienteSalto()
    {
        var local = new PortapapelesLocalFalso();
        using var c = new BrinquitoController(_entrada, _mouse, EscritorioFijo.Uno1920x1080, _tiempo, portapapeles: local);
        c.ConectarAgente(_agente);
        Empujar();
        _entrada.Regreso();
        c.RecibirPortapapeles(Portapapeles.ConTexto("del celular"));
        _agente.Mensajes.Clear();

        Empujar();

        Assert.DoesNotContain(_agente.Mensajes, m => m is Portapapeles);
    }

    [Fact]
    public void ConCompartirPortapapelesApagadoNoSeMandaNiSePide() // RF-16.4
    {
        var local = new PortapapelesLocalFalso();
        using var c = new BrinquitoController(_entrada, _mouse, EscritorioFijo.Uno1920x1080, _tiempo, portapapeles: local);
        c.Portapapeles.Activo = false;
        c.ConectarAgente(_agente);
        local.Copiar("Hola");

        Empujar();
        _entrada.Regreso();

        Assert.DoesNotContain(_agente.Mensajes, m => m is Portapapeles or PedirPortapapeles);
    }

    [Fact]
    public void SinPortapapelesLocalNoSePideNada()
    {
        Saltar();

        _entrada.Regreso();
        _c.RecibirPortapapeles(Portapapeles.ConTexto("x"));

        Assert.DoesNotContain(_agente.Mensajes, m => m is PedirPortapapeles);
    }

    [Fact]
    public void SiWindowsNoDejaEscribirSeAvisaYNoSeRompeNada() // RF-17.1
    {
        var local = new PortapapelesLocalFalso { FallaAlEscribir = true };
        using var c = new BrinquitoController(_entrada, _mouse, EscritorioFijo.Uno1920x1080, _tiempo, portapapeles: local);

        c.RecibirPortapapeles(Portapapeles.ConTexto("x"));

        Assert.NotNull(c.Portapapeles.Aviso);
    }

    [Fact]
    public void AlCerrarDejaDeEscucharElPortapapeles()
    {
        var local = new PortapapelesLocalFalso();
        var c = new BrinquitoController(_entrada, _mouse, EscritorioFijo.Uno1920x1080, _tiempo, portapapeles: local);

        c.Dispose();

        Assert.False(local.TieneSuscriptores);
    }

    [Fact]
    public void ModoYBordeSinEsperarSiguenAlModoYAlBorde()
    {
        Assert.Equal(DeviceMode.NoDevice, _c.ModoSinEsperar);
        Assert.Equal(JumpEdge.Right, _c.BordeSinEsperar);

        _c.ConectarAgente(_agente);
        Assert.Equal(DeviceMode.Ready, _c.ModoSinEsperar);
        Empujar();
        Assert.Equal(DeviceMode.OnDevice, _c.ModoSinEsperar);
        _c.Borde = JumpEdge.Left;
        Assert.Equal(JumpEdge.Left, _c.BordeSinEsperar);
        _c.Pausar();
        Assert.Equal(DeviceMode.Paused, _c.ModoSinEsperar);
    }

    [Fact]
    public async Task LeerModoYBordeSinEsperarNoSeTrabaMientrasOtroHiloTieneElCandado()
    {
        // La tarjeta del borde (hito 4) los lee cada 30 ms en el hilo que también recibe el mouse y el teclado.
        var ct = TestContext.Current.CancellationToken;
        using var soltar = new ManualResetEventSlim();
        using var capturando = new ManualResetEventSlim();
        var mouse = new MouseQueEspera(capturando, soltar);
        using var c = new BrinquitoController(_entrada, mouse, EscritorioFijo.Uno1920x1080, _tiempo);
        c.ConectarAgente(_agente);

        var salto = Task.Run(() => Empujar(), ct); // toma el candado y se queda en Capture
        Assert.True(capturando.Wait(TimeSpan.FromSeconds(5), ct));
        var conCandado = Task.Run(() => c.Modo, ct);

        Assert.Equal(DeviceMode.OnDevice, c.ModoSinEsperar);
        Assert.Equal(JumpEdge.Right, c.BordeSinEsperar);
        await Task.Delay(100, ct);
        Assert.False(conCandado.IsCompleted); // el getter con candado sí espera

        soltar.Set();
        await salto.WaitAsync(TimeSpan.FromSeconds(5), ct);
        Assert.Equal(DeviceMode.OnDevice, await conCandado.WaitAsync(TimeSpan.FromSeconds(5), ct));
    }

    private sealed class MouseQueEspera(ManualResetEventSlim capturando, ManualResetEventSlim soltar) : ILocalMouse
    {
        public void Capture()
        {
            capturando.Set();
            soltar.Wait(TimeSpan.FromSeconds(10));
        }

        public void Release()
        {
        }

        public void MoveCursorTo(int x, int y)
        {
        }
    }
}
