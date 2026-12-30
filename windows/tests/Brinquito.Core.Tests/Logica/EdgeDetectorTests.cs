using Brinquito.Core.Logica;
using Brinquito.Core.Modelo;
using Brinquito.Core.Tests.Dobles;
using Microsoft.Extensions.Time.Testing;

namespace Brinquito.Core.Tests.Logica;

/// <summary>T4.1: cuándo el puntero brinca al dispositivo (RF-2, RF-3.1 a RF-3.3).</summary>
public class EdgeDetectorTests
{
    private readonly FakeTimeProvider _tiempo = new();

    private EdgeDetector Detector(JumpEdge borde = JumpEdge.Right, EscritorioFijo? escritorio = null) =>
        new(escritorio ?? EscritorioFijo.Uno1920x1080, borde, _tiempo);

    private MouseMove En(int dx, int dy, int x, int y) => new(dx, dy, x, y, _tiempo.GetTimestamp());

    [Fact]
    public void SaltaCuandoElEmpujeAcumuladoLlegaA30Px() // RF-3.1
    {
        var detector = Detector();

        Assert.False(detector.Mover(En(10, 0, 1919, 500)));
        Assert.True(detector.Mover(En(25, 0, 1919, 500)));
        Assert.Equal(0, detector.Empuje);
    }

    [Fact]
    public void ConExactamente30PxSalta()
    {
        var detector = Detector();

        Assert.True(detector.Mover(En(30, 0, 1919, 500)));
    }

    [Fact]
    public void UnMovimientoHaciaAdentroReiniciaElEmpuje() // RF-3.2
    {
        var detector = Detector();
        detector.Mover(En(20, 0, 1919, 500));

        Assert.False(detector.Mover(En(-1, 0, 1918, 500)));
        Assert.Equal(0, detector.Empuje);
        Assert.False(detector.Mover(En(15, 0, 1919, 500)));
    }

    [Fact]
    public void UnaPausaDeMasDe300MsReiniciaElEmpuje() // RF-3.2, design.md §4.3
    {
        var detector = Detector();
        detector.Mover(En(20, 0, 1919, 500));
        _tiempo.Advance(TimeSpan.FromMilliseconds(400));

        Assert.False(detector.Mover(En(15, 0, 1919, 500)));
        Assert.Equal(15, detector.Empuje);
    }

    [Fact]
    public void UnaPausaCortaNoReinicia()
    {
        var detector = Detector();
        detector.Mover(En(20, 0, 1919, 500));
        _tiempo.Advance(TimeSpan.FromMilliseconds(200));

        Assert.True(detector.Mover(En(15, 0, 1919, 500)));
    }

    [Fact]
    public void ConUnBotonPresionadoNoSalta() // RF-3.3
    {
        var detector = Detector();
        detector.Botones = MouseButtons.Left;

        Assert.False(detector.Mover(En(100, 0, 1919, 500)));
        Assert.Equal(0, detector.Empuje);
    }

    [Fact]
    public void LejosDelBordeNoAcumula()
    {
        var detector = Detector();

        Assert.False(detector.Mover(En(100, 0, 1000, 500)));
        Assert.Equal(0, detector.Empuje);
    }

    [Fact]
    public void UnMovimientoSoloVerticalEnElBordeNoSumaNiReinicia()
    {
        var detector = Detector();
        detector.Mover(En(20, 0, 1919, 500));

        Assert.False(detector.Mover(En(0, 5, 1919, 505)));
        Assert.Equal(20, detector.Empuje);
    }

    [Fact]
    public void FueraDeTodoMonitorNoSalta()
    {
        var detector = Detector();

        Assert.False(detector.Mover(En(100, 0, 5000, 500)));
    }

    [Fact]
    public void ConDosMonitoresLadoALadoElBordeDelMedioNoCuentaYElExteriorSi() // RF-2.2
    {
        var escritorio = new EscritorioFijo(new PixelRect(0, 0, 1920, 1080), new PixelRect(1920, 0, 3840, 1080));
        var detector = Detector(escritorio: escritorio);

        Assert.False(detector.Mover(En(100, 0, 1919, 500)));
        Assert.True(detector.Mover(En(100, 0, 3839, 500)));
    }

    [Fact]
    public void ConMonitoresDeDistintoAltoCuentaElTramoSinVecino()
    {
        // El de la derecha es más bajo: por debajo de su alto, el borde del primero sí es exterior.
        var escritorio = new EscritorioFijo(new PixelRect(0, 0, 1920, 1080), new PixelRect(1920, 0, 3200, 720));
        var detector = Detector(escritorio: escritorio);

        Assert.True(detector.Mover(En(100, 0, 1919, 900)));
        Assert.False(detector.Mover(En(100, 0, 1919, 300)));
    }

    [Theory]
    [InlineData(JumpEdge.Left, -40, 0, 0, 500)]
    [InlineData(JumpEdge.Top, 0, -40, 900, 0)]
    [InlineData(JumpEdge.Bottom, 0, 40, 900, 1079)]
    [InlineData(JumpEdge.Right, 40, 0, 1919, 500)]
    public void FuncionaEnLosCuatroBordes(JumpEdge borde, int dx, int dy, int x, int y)
    {
        var detector = Detector(borde);

        Assert.True(detector.Mover(En(dx, dy, x, y)));
    }

    [Theory]
    [InlineData(JumpEdge.Left)]
    [InlineData(JumpEdge.Top)]
    [InlineData(JumpEdge.Bottom)]
    public void EnLosOtrosBordesTambienCuentaElVecino(JumpEdge borde)
    {
        // Un monitor a cada lado del principal: ningún borde del principal es exterior.
        var escritorio = new EscritorioFijo(
            new PixelRect(0, 0, 100, 100),
            new PixelRect(-100, 0, 0, 100),
            new PixelRect(0, -100, 100, 0),
            new PixelRect(0, 100, 100, 200));
        var detector = Detector(borde, escritorio);

        var (x, y) = borde switch { JumpEdge.Left => (0, 50), JumpEdge.Top => (50, 0), _ => (50, 99) };
        Assert.False(detector.EnBorde(x, y));
    }

    [Fact]
    public void CambiarElBordeReiniciaElEmpuje()
    {
        var detector = Detector();
        detector.Mover(En(20, 0, 1919, 500));

        detector.Borde = JumpEdge.Left;

        Assert.Equal(0, detector.Empuje);
        Assert.Equal(JumpEdge.Left, detector.Borde);
    }

    [Fact]
    public void NoAceptaUnaDistanciaMenorQueUno() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new EdgeDetector(EscritorioFijo.Uno1920x1080, JumpEdge.Right, _tiempo, 0));
}
