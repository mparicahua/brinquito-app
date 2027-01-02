using Brinquito.Core.Logica;
using Brinquito.Core.Protocolo;
using Microsoft.Extensions.Time.Testing;

namespace Brinquito.Core.Tests.Logica;

/// <summary>T3.2: latido, canal perdido y latencia (RF-7.2, RNF-3).</summary>
public class HeartbeatTests
{
    private readonly FakeTimeProvider _tiempo = new();

    [Fact]
    public void SinEcoDuranteUnSegundoElCanalSePierde()
    {
        var latido = new Heartbeat(_tiempo);

        _tiempo.Advance(TimeSpan.FromMilliseconds(1000));
        Assert.False(latido.Perdido);
        _tiempo.Advance(TimeSpan.FromMilliseconds(1));
        Assert.True(latido.Perdido);
    }

    [Fact]
    public void ElEcoMideLaIdaYVueltaYMantieneVivoElCanal()
    {
        var latido = new Heartbeat(_tiempo);
        var enviado = latido.CrearLatido();
        _tiempo.Advance(TimeSpan.FromMilliseconds(3));

        latido.RecibirEco(new Eco(enviado.Marca, 42));
        _tiempo.Advance(TimeSpan.FromMilliseconds(900));

        Assert.False(latido.Perdido);
        Assert.Equal(TimeSpan.FromMilliseconds(3), latido.IdaYVuelta.Resumen()!.Value.Mediana);
    }

    [Fact]
    public void GuardaLaUltimaIdaYVueltaParaElFrenoDeLaCopia() // hito 4, R-A2
    {
        var latido = new Heartbeat(_tiempo);
        Assert.Null(latido.UltimaIdaYVuelta);

        var primero = latido.CrearLatido();
        _tiempo.Advance(TimeSpan.FromMilliseconds(3));
        latido.RecibirEco(new Eco(primero.Marca, 0));
        var segundo = latido.CrearLatido();
        _tiempo.Advance(TimeSpan.FromMilliseconds(11));
        latido.RecibirEco(new Eco(segundo.Marca, 0));

        Assert.Equal(TimeSpan.FromMilliseconds(11), latido.UltimaIdaYVuelta);
    }

    [Fact]
    public void UnEcoConMarcaDelFuturoNoSeMide()
    {
        var latido = new Heartbeat(_tiempo);

        latido.RecibirEco(new Eco(ulong.MaxValue, 0));

        Assert.Equal(0, latido.IdaYVuelta.Cantidad);
    }

    [Fact]
    public void LasMarcasAvanzanEnMicrosegundos()
    {
        var latido = new Heartbeat(_tiempo);
        var a = latido.CrearLatido();
        _tiempo.Advance(TimeSpan.FromMilliseconds(250));

        Assert.Equal(250_000UL, latido.CrearLatido().Marca - a.Marca);
    }
}

public class LatencyStatsTests
{
    [Fact]
    public void SinMuestrasNoHayResumen() => Assert.Null(new LatencyStats().Resumen());

    [Fact]
    public void CalculaMedianaP95YMaximo()
    {
        var stats = new LatencyStats();
        for (var i = 1; i <= 100; i++)
        {
            stats.Agregar(TimeSpan.FromMilliseconds(i));
        }

        var (mediana, p95, maximo) = stats.Resumen()!.Value;

        Assert.Equal(TimeSpan.FromMilliseconds(51), mediana);
        Assert.Equal(TimeSpan.FromMilliseconds(96), p95);
        Assert.Equal(TimeSpan.FromMilliseconds(100), maximo);
    }

    [Fact]
    public void GuardaSoloLasUltimasMuestras()
    {
        var stats = new LatencyStats(capacidad: 2);
        stats.Agregar(TimeSpan.FromSeconds(9));
        stats.Agregar(TimeSpan.FromMilliseconds(1));
        stats.Agregar(TimeSpan.FromMilliseconds(2));

        Assert.Equal(2, stats.Cantidad);
        Assert.Equal(TimeSpan.FromMilliseconds(2), stats.Resumen()!.Value.Maximo);
    }
}
