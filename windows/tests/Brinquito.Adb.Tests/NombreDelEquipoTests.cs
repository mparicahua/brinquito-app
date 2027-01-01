namespace Brinquito.Adb.Tests;

/// <summary>TE2.1: el nombre legible sale de una sola llamada al shell (RF-E1.2, specs/hito-equipos.md §2.4).</summary>
public class NombreDelEquipoTests
{
    [Fact]
    public void ElComandoPideLosDosNombres()
    {
        Assert.Contains("settings get global device_name", AdbDeviceManager.ComandoNombre, StringComparison.Ordinal);
        Assert.Contains("getprop ro.product.marketname", AdbDeviceManager.ComandoNombre, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Galaxy Tab S10 FE\n@@\n\n", "Galaxy Tab S10 FE")]
    [InlineData("null\n@@\nPOCO F5 Pro\n", "POCO F5 Pro")]
    [InlineData("\n@@\n\n", "23013PC75G")]
    [InlineData("", "23013PC75G")]
    public void LeeLaSalida(string salida, string esperado) =>
        Assert.Equal(esperado, AdbDeviceManager.NombreDesdeSalida(salida, "23013PC75G"));
}
