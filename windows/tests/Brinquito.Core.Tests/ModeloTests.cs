using Brinquito.Core.Modelo;

namespace Brinquito.Core.Tests;

public class ModeloTests
{
    [Fact]
    public void LosBotonesUsanLosBitsDelProtocolo()
    {
        // design.md §6: bit 0 izquierdo, bit 1 derecho, bit 2 central.
        Assert.Equal(0b001, (byte)MouseButtons.Left);
        Assert.Equal(0b010, (byte)MouseButtons.Right);
        Assert.Equal(0b100, (byte)MouseButtons.Middle);
        Assert.Equal(0b111, (byte)(MouseButtons.Left | MouseButtons.Right | MouseButtons.Middle));
    }

    [Fact]
    public void ElBordeDeSaltoPorDefectoEsElDerecho()
    {
        // RF-2.1.
        Assert.Equal(JumpEdge.Right, default);
    }

    [Fact]
    public void ElModoInicialEsSinDispositivo()
    {
        // design.md §4.2: la máquina arranca en SinDispositivo.
        Assert.Equal(DeviceMode.NoDevice, default);
    }

    [Theory]
    [InlineData(0, 0, 1920, 1080, 1920, 1080)]
    [InlineData(-1280, 0, 0, 1024, 1280, 1024)]
    public void ElRectanguloCalculaAnchoYAlto(int left, int top, int right, int bottom, int ancho, int alto)
    {
        var rect = new PixelRect(left, top, right, bottom);

        Assert.Equal(ancho, rect.Width);
        Assert.Equal(alto, rect.Height);
    }
}
