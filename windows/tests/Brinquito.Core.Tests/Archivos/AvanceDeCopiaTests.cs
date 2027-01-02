using Brinquito.Core.Archivos;
using Microsoft.Extensions.Time.Testing;

namespace Brinquito.Core.Tests.Archivos;

/// <summary>TA1.2: avance total, velocidad y tiempo que falta (RF-A4.1).</summary>
public class AvanceDeCopiaTests
{
    private const long MB = 1024 * 1024;
    private readonly FakeTimeProvider _tiempo = new();

    [Fact]
    public void JuntaLoCopiadoDeCadaArchivoEnUnTotal()
    {
        var avance = new AvanceDeCopia(_tiempo, 2, 30 * MB);
        avance.EmpezarArchivo("a.mp4");
        avance.Sumar(10 * MB);
        avance.EmpezarArchivo("b.mp4");
        avance.Sumar(5 * MB);

        var actual = avance.Actual();
        Assert.Equal("b.mp4", actual.Archivo);
        Assert.Equal(2, actual.Numero);
        Assert.Equal(2, actual.Archivos);
        Assert.Equal(15 * MB, actual.Copiados);
        Assert.Equal(0.5, actual.Fraccion);
    }

    [Fact]
    public void CalculaLaVelocidadYElTiempoQueFalta()
    {
        var avance = new AvanceDeCopia(_tiempo, 1, 100 * MB);
        avance.EmpezarArchivo("video.mp4");
        avance.Sumar(0);
        for (var i = 0; i < 10; i++)
        {
            _tiempo.Advance(TimeSpan.FromMilliseconds(100));
            avance.Sumar(2 * MB); // 20 MB/s
        }

        var actual = avance.Actual();
        Assert.Equal(20 * MB, actual.BytesPorSegundo!.Value, 0.01 * MB);
        Assert.Equal(4, actual.Falta!.Value.TotalSeconds, 0.01); // faltan 80 MB
        Assert.Equal("1 de 1 · 20 MB de 100 MB · 20 MB/s · faltan 4 s", actual.Detalle());
    }

    [Fact]
    public void LaVelocidadUsaSoloLosUltimosTresSegundos()
    {
        var avance = new AvanceDeCopia(_tiempo, 1, 1000 * MB);
        avance.Sumar(0);
        for (var i = 0; i < 20; i++)
        {
            _tiempo.Advance(TimeSpan.FromMilliseconds(100));
            avance.Sumar(3 * MB); // 30 MB/s los primeros 2 s
        }

        for (var i = 0; i < 40; i++)
        {
            _tiempo.Advance(TimeSpan.FromMilliseconds(100));
            avance.Sumar(MB); // 10 MB/s los últimos 4 s
        }

        Assert.Equal(10 * MB, avance.Actual().BytesPorSegundo!.Value, 0.5 * MB);
    }

    [Fact]
    public void AlPrincipioNoInventaVelocidad()
    {
        var avance = new AvanceDeCopia(_tiempo, 3, 10 * MB);
        avance.EmpezarArchivo("a.jpg");
        avance.Sumar(MB);
        _tiempo.Advance(TimeSpan.FromMilliseconds(100));
        avance.Sumar(MB);

        var actual = avance.Actual();
        Assert.Null(actual.BytesPorSegundo);
        Assert.Null(actual.Falta);
        Assert.Equal("1 de 3 · 2 MB de 10 MB", actual.Detalle());
    }

    [Fact]
    public void UnEnvioVacioEstaCompleto()
    {
        Assert.Equal(1, new AvanceDeCopia(_tiempo, 0, 0).Actual().Fraccion);
    }

    [Theory]
    [InlineData(0L, "0 B")]
    [InlineData(500L, "500 B")]
    [InlineData(369_199L, "361 KB")]
    [InlineData(1_572_864L, "1,5 MB")]
    [InlineData(859_832_320L, "820 MB")]
    [InlineData(1_288_490_189L, "1,2 GB")]
    public void EscribeLosTamanosParaElUsuario(long bytes, string esperado)
    {
        Assert.Equal(esperado, Bytes.Texto(bytes));
    }

    [Fact]
    public void ElTiempoLargoSeDiceEnMinutos()
    {
        var avance = new Avance("a", 1, 1, 0, 100, 1, TimeSpan.FromSeconds(95));

        Assert.EndsWith("faltan 1 min 35 s", avance.Detalle(), StringComparison.Ordinal);
    }
}
