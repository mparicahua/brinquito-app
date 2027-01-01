using Brinquito.Core.Logica;
using Brinquito.Core.Modelo;
using Brinquito.Core.Protocolo;

namespace Brinquito.Core.Tests.Logica;

/// <summary>T4.2: transiciones de design.md §4.2 y el orden de las órdenes (RF-3, RF-6, RF-7).</summary>
public class ModeStateMachineTests
{
    private static ModeStateMachine EnDispositivo()
    {
        var m = new ModeStateMachine();
        m.AgenteConectado();
        m.Saltar(1919, 500);
        return m;
    }

    [Fact]
    public void EmpiezaSinDispositivo() => Assert.Equal(DeviceMode.NoDevice, new ModeStateMachine().Modo);

    [Fact]
    public void SinAgenteNoSalta()
    {
        var m = new ModeStateMachine();

        Assert.Empty(m.Saltar(1, 1));
        Assert.Equal(DeviceMode.NoDevice, m.Modo);
    }

    [Fact]
    public void AlSaltarCapturaYHaceAparecerElPuntero()
    {
        var m = new ModeStateMachine();
        m.AgenteConectado();

        var ordenes = m.Saltar(1919, 500);

        Assert.Equal(DeviceMode.OnDevice, m.Modo);
        Assert.Equal<Orden>(
            [new CapturarMouse(), new CapturarTeclado(), new EnviarMensaje(new Mover(1, 0)), new EnviarMensaje(new Mover(-1, 0)), new MandarPortapapelesAlCelular(), new EnviarMensaje(new Teclado(true))],
            ordenes);
    }

    [Fact]
    public void LaTeclaDeRegresoLiberaPrimeroVuelveAlPuntoDeSalidaYSueltaLosBotones()
    {
        var m = EnDispositivo();

        var ordenes = m.TeclaDeRegreso();

        Assert.Equal(DeviceMode.Ready, m.Modo);
        Assert.Equal<Orden>(
            [new LiberarMouse(), new LiberarTeclado(), new MoverPuntero(1919, 500), new EnviarMensaje(new Botones(MouseButtons.None)), new EnviarMensaje(Teclas.Vacio), new EnviarMensaje(new Teclado(false)), new TraerPortapapelesDelCelular()],
            ordenes);
    }

    [Fact]
    public void ElPortapapelesVaAntesDeCrearElTeclado() // RF-14.1: un Ctrl+V inmediato pega lo nuevo
    {
        var m = new ModeStateMachine();
        m.AgenteConectado();

        var ordenes = m.Saltar(1919, 500).ToList();

        Assert.True(ordenes.FindIndex(o => o is MandarPortapapelesAlCelular) < ordenes.IndexOf(new EnviarMensaje(new Teclado(true))));
    }

    [Fact]
    public void VolverPorFalloNoPideElPortapapeles() // RF-14.4
    {
        Assert.DoesNotContain(EnDispositivo().SesionBloqueada(), o => o is TraerPortapapelesDelCelular);
        Assert.DoesNotContain(EnDispositivo().CanalPerdido(), o => o is TraerPortapapelesDelCelular);
        Assert.DoesNotContain(EnDispositivo().Pausar(), o => o is TraerPortapapelesDelCelular);
        Assert.DoesNotContain(EnDispositivo().Detener(), o => o is TraerPortapapelesDelCelular);
    }

    [Fact]
    public void LaTeclaDeRegresoEnLaPcNoHaceNada()
    {
        var m = new ModeStateMachine();
        m.AgenteConectado();

        Assert.Empty(m.TeclaDeRegreso());
        Assert.Equal(DeviceMode.Ready, m.Modo);
    }

    [Fact]
    public void AlBloquearLaSesionVuelveALaPc()
    {
        var m = EnDispositivo();

        Assert.IsType<LiberarMouse>(m.SesionBloqueada()[0]);
        Assert.Equal(DeviceMode.Ready, m.Modo);
    }

    [Fact]
    public void SiSePierdeElCanalEnElDispositivoLiberaSinMandarNada()
    {
        var m = EnDispositivo();

        var ordenes = m.CanalPerdido();

        Assert.Equal(DeviceMode.NoDevice, m.Modo);
        Assert.Equal<Orden>([new LiberarMouse(), new LiberarTeclado(), new MoverPuntero(1919, 500)], ordenes);
    }

    [Fact]
    public void SiSePierdeElCanalEnLaPcSoloCambiaDeEstado()
    {
        var m = new ModeStateMachine();
        m.AgenteConectado();

        Assert.Empty(m.CanalPerdido());
        Assert.Equal(DeviceMode.NoDevice, m.Modo);
    }

    [Fact]
    public void PausarDesdeElDispositivoLiberaYQuedaPausado()
    {
        var m = EnDispositivo();

        Assert.IsType<LiberarMouse>(m.Pausar()[0]);
        Assert.Equal(DeviceMode.Paused, m.Modo);
        Assert.Empty(m.Saltar(1, 1));
    }

    [Fact]
    public void PausarYReanudarDesdeListo()
    {
        var m = new ModeStateMachine();
        m.AgenteConectado();

        m.Pausar();
        Assert.Equal(DeviceMode.Paused, m.Modo);
        m.Reanudar();
        Assert.Equal(DeviceMode.Ready, m.Modo);
    }

    [Fact]
    public void SinDispositivoNoSePausaNiSeReanuda()
    {
        var m = new ModeStateMachine();

        m.Pausar();
        m.Reanudar();

        Assert.Equal(DeviceMode.NoDevice, m.Modo);
    }

    [Fact]
    public void ElCanalPerdidoDesdePausadoVaASinDispositivo()
    {
        var m = new ModeStateMachine();
        m.AgenteConectado();
        m.Pausar();

        m.CanalPerdido();

        Assert.Equal(DeviceMode.NoDevice, m.Modo);
    }

    [Fact]
    public void ConectarDeNuevoNoSacaDePausado()
    {
        var m = new ModeStateMachine();
        m.AgenteConectado();
        m.Pausar();

        m.AgenteConectado();

        Assert.Equal(DeviceMode.Paused, m.Modo);
    }

    [Fact]
    public void DetenerDesdeElDispositivoLibera()
    {
        var m = EnDispositivo();

        Assert.IsType<LiberarMouse>(m.Detener()[0]);
        Assert.Equal(DeviceMode.Ready, m.Modo);
    }

    [Fact]
    public void DetenerEnLaPcNoHaceNada() => Assert.Empty(new ModeStateMachine().Detener());
}
