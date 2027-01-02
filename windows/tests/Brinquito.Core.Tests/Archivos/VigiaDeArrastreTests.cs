using Brinquito.Core.Archivos;
using Brinquito.Core.Modelo;
using Brinquito.Core.Tests.Dobles;
using Microsoft.Extensions.Time.Testing;

namespace Brinquito.Core.Tests.Archivos;

/// <summary>TA1.3: cuándo y dónde aparece la tarjeta "Soltar aquí" (RF-A1).</summary>
public class VigiaDeArrastreTests
{
    private static readonly PixelRect Laptop = new(0, 0, 1920, 1080);
    private readonly FakeTimeProvider _tiempo = new();
    private readonly VigiaDeArrastre _vigia;

    public VigiaDeArrastreTests() => _vigia = new VigiaDeArrastre(new EscritorioFijo(Laptop), _tiempo);

    [Fact]
    public void ConElBotonPresionadoYQuietoEnElBordeAparecePasado300Ms() // RF-A1.1
    {
        Assert.False(_vigia.Revisar(1919, 500, true));
        _tiempo.Advance(TimeSpan.FromMilliseconds(299));
        Assert.False(_vigia.Revisar(1919, 500, true));
        _tiempo.Advance(TimeSpan.FromMilliseconds(1));
        Assert.True(_vigia.Revisar(1919, 500, true));
    }

    [Fact]
    public void AparecePorUnaSolaVezMientrasNoSeSuelteElBoton()
    {
        _vigia.Revisar(1919, 500, true);
        _tiempo.Advance(VigiaDeArrastre.Espera);
        Assert.True(_vigia.Revisar(1919, 500, true));
        _tiempo.Advance(TimeSpan.FromSeconds(1));
        Assert.False(_vigia.Revisar(1919, 500, true));

        _vigia.Revisar(1919, 500, false); // soltó
        _vigia.Revisar(1919, 500, true);
        _tiempo.Advance(VigiaDeArrastre.Espera);
        Assert.True(_vigia.Revisar(1919, 500, true));
    }

    [Fact]
    public void SinBotonPresionadoNoAparece()
    {
        _vigia.Revisar(1919, 500, false);
        _tiempo.Advance(TimeSpan.FromSeconds(2));

        Assert.False(_vigia.Revisar(1919, 500, false));
    }

    [Fact]
    public void LejosDelBordeNoAparece()
    {
        _vigia.Revisar(1900, 500, true);
        _tiempo.Advance(TimeSpan.FromSeconds(2));

        Assert.False(_vigia.Revisar(1900, 500, true));
    }

    [Fact]
    public void SiSaleDelBordeElTiempoEmpiezaDeNuevo()
    {
        _vigia.Revisar(1919, 500, true);
        _tiempo.Advance(TimeSpan.FromMilliseconds(200));
        _vigia.Revisar(1800, 500, true);
        _vigia.Revisar(1919, 500, true);
        _tiempo.Advance(TimeSpan.FromMilliseconds(200));

        Assert.False(_vigia.Revisar(1919, 500, true));
    }

    [Fact]
    public void UsaElBordeDeSaltoDelEquipo() // RF-E3
    {
        _vigia.Borde = JumpEdge.Left;
        _vigia.Revisar(0, 500, true);
        _tiempo.Advance(VigiaDeArrastre.Espera);

        Assert.True(_vigia.Revisar(0, 500, true));
        Assert.Equal(JumpEdge.Left, _vigia.Borde);
    }

    [Fact]
    public void EntreDosMonitoresNoHayBorde() // RF-2.2
    {
        var vigia = new VigiaDeArrastre(new EscritorioFijo(Laptop, new PixelRect(1920, 0, 3840, 1080)), _tiempo);
        vigia.Revisar(1919, 500, true);
        _tiempo.Advance(TimeSpan.FromSeconds(1));

        Assert.False(vigia.Revisar(1919, 500, true));
    }

    [Theory]
    [InlineData(JumpEdge.Right, 1919, 500, 1660, 440)]
    [InlineData(JumpEdge.Right, 1919, 10, 1660, 0)]
    [InlineData(JumpEdge.Right, 1919, 1075, 1660, 960)]
    [InlineData(JumpEdge.Left, 0, 500, 0, 440)]
    [InlineData(JumpEdge.Top, 900, 0, 770, 0)]
    [InlineData(JumpEdge.Bottom, 900, 1079, 770, 960)]
    public void LaTarjetaVaPegadaAlBordeConElPunteroAdentro(JumpEdge borde, int x, int y, int izquierda, int arriba)
    {
        var tarjeta = VigiaDeArrastre.Tarjeta([Laptop], borde, x, y, 260, 120);

        Assert.Equal(new PixelRect(izquierda, arriba, izquierda + 260, arriba + 120), tarjeta);
        Assert.InRange(x, tarjeta.Left, tarjeta.Right - 1);
        Assert.InRange(y, tarjeta.Top, tarjeta.Bottom - 1);
    }

    [Fact]
    public void LaTarjetaVaEnElMonitorDondeEstaElPuntero()
    {
        var derecha = new PixelRect(1920, 0, 3200, 1024);

        var tarjeta = VigiaDeArrastre.Tarjeta([Laptop, derecha], JumpEdge.Right, 3199, 500, 260, 120);

        Assert.Equal(3200 - 260, tarjeta.Left);
    }

    [Fact]
    public void LosTextosDeLaTarjeta()
    {
        Assert.Equal("Soltar aquí para mandar al POCO F5 Pro", TextosDeZona.Invitacion("POCO F5 Pro"));
        Assert.Equal("Soltar aquí para mandar al celular", TextosDeZona.Invitacion(null));
        Assert.Equal("Soltar para mandar 1 archivo al POCO F5 Pro", TextosDeZona.Acepta(1, false, "POCO F5 Pro"));
        Assert.Equal("Soltar para mandar 3 archivos al POCO F5 Pro", TextosDeZona.Acepta(3, false, "POCO F5 Pro"));
        Assert.Equal("Soltar para mandar 1 carpeta al POCO F5 Pro", TextosDeZona.Acepta(1, true, "POCO F5 Pro"));
        Assert.Equal("Soltar para mandar 4 elementos al POCO F5 Pro", TextosDeZona.Acepta(4, true, "POCO F5 Pro"));
        Assert.Equal("Esto no se puede mandar todavía", TextosDeZona.NoSePuede);
    }
}
