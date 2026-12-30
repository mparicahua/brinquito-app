using Brinquito.Core.Logica;
using Brinquito.Core.Protocolo;
using Microsoft.Extensions.Time.Testing;

namespace Brinquito.Core.Tests.Logica;

/// <summary>T4.3: agrupar el movimiento en ventanas de 4 ms sin perderlo (RF-4.2, RF-4.3).</summary>
public class MotionCoalescerTests
{
    private readonly FakeTimeProvider _tiempo = new();

    [Fact]
    public void ElPrimerMovimientoSePuedeMandarEnSeguida()
    {
        var c = new MotionCoalescer(_tiempo);

        Assert.True(c.Agregar(3, 4));
        Assert.Equal([new Mover(3, 4)], c.Tomar());
        Assert.False(c.HayPendiente);
    }

    [Fact]
    public void LoQueLlegaDentroDeLaVentanaSeSuma()
    {
        var c = new MotionCoalescer(_tiempo);
        c.Agregar(1, 0);
        c.Tomar();

        _tiempo.Advance(TimeSpan.FromMilliseconds(1));
        Assert.False(c.Agregar(2, 1));
        _tiempo.Advance(TimeSpan.FromMilliseconds(1));
        Assert.False(c.Agregar(3, -1));
        _tiempo.Advance(TimeSpan.FromMilliseconds(2));
        Assert.True(c.Agregar(1, 0));

        Assert.Equal([new Mover(6, 0)], c.Tomar());
    }

    [Fact]
    public void ConMultiplicador15NoSePierdenFraccionesEn1000MovimientosDe1Px()
    {
        var c = new MotionCoalescer(_tiempo, velocidad: 1.5);
        var total = 0;

        for (var i = 0; i < 1000; i++)
        {
            c.Agregar(1, 0);
            total += c.Tomar().Sum(m => m.Dx);
        }

        Assert.Equal(1500, total);
    }

    [Fact]
    public void ConMultiplicadorBajoTampocoSePierdeNada()
    {
        var c = new MotionCoalescer(_tiempo, velocidad: 0.3);
        var total = 0;

        for (var i = 0; i < 1000; i++)
        {
            c.Agregar(0, -1);
            total += c.Tomar().Sum(m => m.Dy);
        }

        Assert.Equal(-300, total);
    }

    [Fact]
    public void MovimientosDeMasDe32767SeParten()
    {
        var c = new MotionCoalescer(_tiempo);
        c.Agregar(40000, -70000);

        var mensajes = c.Tomar();

        Assert.Equal(40000, mensajes.Sum(m => m.Dx));
        Assert.Equal(-70000, mensajes.Sum(m => m.Dy));
        Assert.Equal(3, mensajes.Count);
    }

    [Fact]
    public void SinPendienteTomarNoDevuelveNada()
    {
        var c = new MotionCoalescer(_tiempo, velocidad: 0.25);
        c.Agregar(1, 0); // 0,25 redondea a 0

        Assert.False(c.HayPendiente);
        Assert.Empty(c.Tomar());
    }

    [Theory]
    [InlineData(0.1, 0.25)]
    [InlineData(10, 4)]
    [InlineData(double.NaN, 1)]
    [InlineData(2, 2)]
    public void LaVelocidadQuedaEntre025Y4(double pedida, double esperada) =>
        Assert.Equal(esperada, new MotionCoalescer(_tiempo, pedida).Velocidad);

    [Fact]
    public void ReiniciarDescartaLoPendiente()
    {
        var c = new MotionCoalescer(_tiempo);
        c.Agregar(5, 5);

        c.Reiniciar();

        Assert.False(c.HayPendiente);
        Assert.True(c.Agregar(1, 1));
    }
}
