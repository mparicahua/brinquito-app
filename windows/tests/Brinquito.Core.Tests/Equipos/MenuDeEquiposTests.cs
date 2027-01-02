using Brinquito.Core.Equipos;
using Brinquito.Core.Modelo;

namespace Brinquito.Core.Tests.Equipos;

/// <summary>Las líneas del submenú Equipos y la línea de estado (RF-E1).</summary>
public class MenuDeEquiposTests
{
    private static readonly DeviceInfo Poco = new("35c3c100", "23013PC75G", 15, DeviceState.Ready, "POCO F5 Pro");
    private static readonly DeviceInfo Tablet = new("R52X", "SM-X520", 14, DeviceState.Ready, "Galaxy Tab S10 FE");

    [Fact]
    public void SinEquiposHayUnaLineaDeshabilitada() // RF-E1.6
    {
        var linea = Assert.Single(MenuDeEquipos.Lineas([], null));

        Assert.Equal("Ningún equipo conectado", linea.Texto);
        Assert.False(linea.Habilitada);
        Assert.Null(linea.Serial);
    }

    [Fact]
    public void CadaEquipoLlevaNombreYAndroidYElActivoSuCheck() // RF-E1.2, RF-E1.3
    {
        var lineas = MenuDeEquipos.Lineas([Poco, Tablet], "R52X");

        Assert.Equal(["POCO F5 Pro · Android 15", "Galaxy Tab S10 FE · Android 14"], lineas.Select(l => l.Texto));
        Assert.Equal([false, true], lineas.Select(l => l.Marcada));
        Assert.All(lineas, l => Assert.True(l.Habilitada));
        Assert.Equal(["35c3c100", "R52X"], lineas.Select(l => l.Serial));
    }

    [Fact]
    public void NoAutorizadoYAndroidViejoSalenDeshabilitadosConLaRazon() // RF-E1.4
    {
        var lineas = MenuDeEquipos.Lineas(
            [new DeviceInfo("a", "SM-A105", null, DeviceState.Unauthorized), new DeviceInfo("b", "Moto G", 9, DeviceState.Ready)],
            null);

        Assert.Equal("SM-A105 · acepta el aviso de depuración USB", lineas[0].Texto);
        Assert.Equal("Moto G · necesita Android 10", lineas[1].Texto);
        Assert.All(lineas, l => Assert.False(l.Habilitada));
    }

    [Theory]
    [InlineData(1, "")]
    [InlineData(2, " (y 1 equipo más)")]
    [InlineData(3, " (y 2 equipos más)")]
    public void LaLineaDeEstadoCuentaLosDemas(int cuantos, string esperado) // RF-E1.7
    {
        var lista = Enumerable.Range(0, cuantos).Select(i => new DeviceInfo($"s{i}", "m", 15, DeviceState.Ready)).ToList();
        lista.Add(new DeviceInfo("off", "off", null, DeviceState.Offline));

        Assert.Equal(esperado, MenuDeEquipos.Otros(lista, "s0"));
    }
}
