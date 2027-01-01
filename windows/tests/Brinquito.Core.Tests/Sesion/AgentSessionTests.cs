using Brinquito.Core.Logica;
using Brinquito.Core.Protocolo;
using Brinquito.Core.Sesion;
using Brinquito.Core.Tests.Dobles;
using Microsoft.Extensions.Time.Testing;

namespace Brinquito.Core.Tests.Sesion;

/// <summary>Saludo, envío, latido y corte con un agente en memoria (T3.2, T3.3, RF-7).</summary>
public class AgentSessionTests
{
    private static readonly TimeSpan Espera = TimeSpan.FromSeconds(5);
    private readonly FakeTimeProvider _tiempo = new();
    private readonly AgenteEnMemoria _agente = new();
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    private AgentSession Sesion() => new(_agente, _tiempo);

    [Fact]
    public async Task SaludaYRecibeListo()
    {
        var sesion = Sesion();

        var listo = await sesion.SaludarAsync(TimeSpan.FromSeconds(3), _ct);

        Assert.Equal(new Listo(15, 1220, 2712), listo);
        Assert.Equal(listo, sesion.Listo);
        Assert.Equal(new Hola(ProtocolVersion.Actual), _agente.Copia()[0]);
    }

    [Fact]
    public async Task UnErrorDelAgenteSeExplicaEnUnaFrase()
    {
        _agente.RespuestaAlSaludo = new ErrorAgente(CodigoError.SinMouseVirtual);

        var e = await Assert.ThrowsAsync<AgentException>(() => Sesion().SaludarAsync(TimeSpan.FromSeconds(3), _ct));

        Assert.Equal(CodigoError.SinMouseVirtual, e.Codigo);
        Assert.Contains("Depuración USB (ajustes de seguridad)", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SiElAgenteNoContestaElSaludoFallaAlLlegarAlLimite() // RF-1.4
    {
        _agente.RespuestaAlSaludo = null;
        var saludo = Sesion().SaludarAsync(TimeSpan.FromSeconds(3), _ct);

        _tiempo.Advance(TimeSpan.FromSeconds(3));

        var e = await Assert.ThrowsAsync<AgentException>(() => saludo.WaitAsync(Espera, _ct));
        Assert.Contains("3 s", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SiElAgenteCierraAntesDeSaludarFalla()
    {
        _agente.RespuestaAlSaludo = null;
        _agente.Cortar();

        await Assert.ThrowsAsync<AgentException>(() => Sesion().SaludarAsync(TimeSpan.FromSeconds(3), _ct));
    }

    [Fact]
    public async Task UnaRespuestaFueraDelProtocoloEnElSaludoFalla()
    {
        _agente.RespuestaAlSaludo = null;
        _agente.MandarBytes(0x55);

        await Assert.ThrowsAsync<AgentException>(() => Sesion().SaludarAsync(TimeSpan.FromSeconds(3), _ct));
    }

    [Fact]
    public async Task MandaLoEncoladoYTerminaCuandoSeCortaElCanal() // RF-7.1
    {
        var sesion = Sesion();
        await sesion.SaludarAsync(TimeSpan.FromSeconds(3), _ct);
        var ejecucion = sesion.EjecutarAsync(_ct);

        sesion.Enviar(new Mover(3, 4));
        sesion.Enviar(new Mover(1, 1));
        await Esperar(() => _agente.Copia().OfType<Mover>().Count() == 2);
        _agente.Cortar();

        var motivo = await ejecucion.WaitAsync(Espera, _ct);
        Assert.Contains("cable", motivo, StringComparison.Ordinal);
        Assert.Equal<Mensaje>([new Mover(3, 4), new Mover(1, 1)], _agente.Copia().OfType<Mover>());
    }

    [Fact]
    public async Task MandaLatidosYMideLaLatencia() // RNF-3, T5.3
    {
        var sesion = Sesion();
        await sesion.SaludarAsync(TimeSpan.FromSeconds(3), _ct);
        var ejecucion = sesion.EjecutarAsync(_ct);

        for (var i = 0; i < 4; i++)
        {
            await Esperar(() => _agente.Copia().OfType<Latido>().Count() > i);
            _tiempo.Advance(Heartbeat.Intervalo);
        }

        Assert.True(sesion.Latido.IdaYVuelta.Cantidad >= 3);
        Assert.False(ejecucion.IsCompleted);
        _agente.Cortar();
        await ejecucion.WaitAsync(Espera, _ct);
    }

    [Fact]
    public async Task SinEcoDuranteUnSegundoTerminaPorqueElCelularNoResponde() // RF-7.2
    {
        var sesion = Sesion();
        await sesion.SaludarAsync(TimeSpan.FromSeconds(3), _ct);
        _agente.ContestaLatidos = false;
        var ejecucion = sesion.EjecutarAsync(_ct);

        for (var i = 0; i < 6 && !ejecucion.IsCompleted; i++)
        {
            await Esperar(() => ejecucion.IsCompleted || _agente.Copia().OfType<Latido>().Count() > i);
            _tiempo.Advance(Heartbeat.Intervalo);
        }

        var motivo = await ejecucion.WaitAsync(Espera, _ct);
        Assert.Contains("dejó de responder", motivo, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AvisaCuandoElAgenteMandaSuPortapapeles() // RF-14.2
    {
        var sesion = Sesion();
        var recibidos = new List<Portapapeles>();
        sesion.PortapapelesRecibido += p =>
        {
            lock (recibidos)
            {
                recibidos.Add(p);
            }
        };
        await sesion.SaludarAsync(TimeSpan.FromSeconds(3), _ct);
        var ejecucion = sesion.EjecutarAsync(_ct);

        _agente.Mandar(Portapapeles.ConTexto("del celular"));
        await Esperar(() =>
        {
            lock (recibidos)
            {
                return recibidos.Count == 1;
            }
        });
        _agente.Cortar();
        await ejecucion.WaitAsync(Espera, _ct);

        Assert.Equal([Portapapeles.ConTexto("del celular")], recibidos);
    }

    [Fact]
    public async Task UnErrorDelAgenteDuranteLaSesionLaTermina()
    {
        var sesion = Sesion();
        await sesion.SaludarAsync(TimeSpan.FromSeconds(3), _ct);
        var ejecucion = sesion.EjecutarAsync(_ct);

        _agente.Mandar(new ErrorAgente(CodigoError.MensajeDesconocido));

        var motivo = await ejecucion.WaitAsync(Espera, _ct);
        Assert.Contains("no entiende", motivo, StringComparison.Ordinal);
    }

    [Fact]
    public async Task BytesFueraDelProtocoloTerminanLaSesion()
    {
        var sesion = Sesion();
        await sesion.SaludarAsync(TimeSpan.FromSeconds(3), _ct);
        var ejecucion = sesion.EjecutarAsync(_ct);

        _agente.MandarBytes(0x55);

        Assert.Contains("protocolo", await ejecucion.WaitAsync(Espera, _ct), StringComparison.Ordinal);
    }

    [Fact]
    public async Task SiFallaElEnvioLaSesionTermina()
    {
        var sesion = Sesion();
        await sesion.SaludarAsync(TimeSpan.FromSeconds(3), _ct);
        _agente.FallaAlEnviar = true;

        var motivo = await sesion.EjecutarAsync(_ct).WaitAsync(Espera, _ct);

        Assert.Contains("cable desconectado", motivo, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AlCancelarSeDespideConChau()
    {
        var sesion = Sesion();
        await sesion.SaludarAsync(TimeSpan.FromSeconds(3), _ct);
        using var cancelar = CancellationTokenSource.CreateLinkedTokenSource(_ct);
        var ejecucion = sesion.EjecutarAsync(cancelar.Token);

        await cancelar.CancelAsync();

        Assert.Equal("Brinquito se detuvo.", await ejecucion.WaitAsync(Espera, _ct));
        Assert.Equal(Chau.Instancia, _agente.Copia()[^1]);
    }

    [Fact]
    public async Task GuardaLosIntervalosEntreMovimientos() // RNF-2
    {
        var sesion = Sesion();
        await sesion.SaludarAsync(TimeSpan.FromSeconds(3), _ct);
        var ejecucion = sesion.EjecutarAsync(_ct);

        sesion.Enviar(new Mover(1, 0));
        await Esperar(() => _agente.Copia().OfType<Mover>().Count() == 1);
        _tiempo.Advance(TimeSpan.FromMilliseconds(8));
        sesion.Enviar(new Mover(1, 0));
        await Esperar(() => _agente.Copia().OfType<Mover>().Count() == 2);
        _tiempo.Advance(TimeSpan.FromMilliseconds(150)); // una pausa (más de 100 ms) no cuenta
        sesion.Enviar(new Mover(1, 0));
        await Esperar(() => _agente.Copia().OfType<Mover>().Count() == 3);

        Assert.Equal(1, sesion.IntervalosDeMovimiento.Cantidad);
        Assert.Equal(TimeSpan.FromMilliseconds(8), sesion.IntervalosDeMovimiento.Resumen()!.Value.Maximo);
        _agente.Cortar();
        await ejecucion.WaitAsync(Espera, _ct);
    }

    [Fact]
    public void LosCodigosDeErrorTienenExplicacion()
    {
        foreach (var codigo in Enum.GetValues<CodigoError>())
        {
            Assert.False(string.IsNullOrWhiteSpace(AgentException.Describir(codigo)));
        }

        Assert.Contains("99", AgentException.Describir((CodigoError)99), StringComparison.Ordinal);
        Assert.Null(new AgentException("x").Codigo);
        Assert.NotNull(new AgentException());
        Assert.NotNull(new AgentException("x", new InvalidOperationException()).InnerException);
    }

    /// <summary>Espera, sin depender del reloj falso, a que algo que corre en otro hilo pase.</summary>
    internal static async Task Esperar(Func<bool> condicion)
    {
        var limite = DateTime.UtcNow + Espera;
        while (!condicion())
        {
            if (DateTime.UtcNow > limite)
            {
                throw new TimeoutException("La condición no se cumplió a tiempo.");
            }

            await Task.Delay(5);
        }
    }
}
