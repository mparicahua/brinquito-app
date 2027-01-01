using Brinquito.Core.Equipos;
using Brinquito.Core.Modelo;

namespace Brinquito.Core.Tests.Equipos;

/// <summary>El nombre que ve el usuario en el menú Equipos (RF-E1.2, specs/hito-equipos.md §2.4).</summary>
public class NombreLegibleTests
{
    [Fact]
    public void UsaElNombreDelEquipoEnSusAjustes() =>
        Assert.Equal("Tablet de Mharco", NombreLegible.Elegir("Tablet de Mharco\n", "Galaxy Tab S10 FE", "SM-X520"));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  \n")]
    [InlineData("null")]
    public void SinNombreDeAjustesUsaElComercial(string? nombre) =>
        Assert.Equal("POCO F5 Pro", NombreLegible.Elegir(nombre, "POCO F5 Pro", "23013PC75G"));

    [Fact]
    public void SinNingunoUsaElModeloSinGuionesBajos() =>
        Assert.Equal("Pixel 8", NombreLegible.Elegir(null, "", "Pixel_8"));

    [Fact]
    public void ElNombreDelDispositivoCaeAlModeloSiNoHayNombre()
    {
        Assert.Equal("23013PC75G", new DeviceInfo("35c3c100", "23013PC75G", 15, DeviceState.Ready).Nombre);
        Assert.Equal("POCO F5 Pro", new DeviceInfo("35c3c100", "23013PC75G", 15, DeviceState.Ready, "POCO F5 Pro").Nombre);
    }
}
