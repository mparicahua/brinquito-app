using Brinquito.Core.Equipos;
using Brinquito.Core.Modelo;

namespace Brinquito.Core.Tests.Equipos;

/// <summary>Qué equipo usa Brinquito (RF-E2, specs/hito-equipos.md §2.2; decidido por Mharco: usar el otro).</summary>
public class EquipoElegidoTests
{
    private static readonly DeviceInfo Poco = new("35c3c100", "23013PC75G", 15, DeviceState.Ready, "POCO F5 Pro");
    private static readonly DeviceInfo Tablet = new("R52X", "SM-X520", 14, DeviceState.Ready, "Galaxy Tab S10 FE");
    private static readonly DeviceInfo Fantasma = new("127.0.0.1:5037", "127.0.0.1:5037", null, DeviceState.Offline);

    [Fact]
    public void SinEquiposNoEligeNada() => Assert.Null(EquipoElegido.Elegir([], null));

    [Fact]
    public void UsaElRecordadoSiEstaConectado()
    {
        var eleccion = EquipoElegido.Elegir([Poco, Tablet], "R52X");

        Assert.Equal(Tablet, eleccion?.Equipo);
        Assert.False(eleccion?.Sustituto);
        Assert.True(eleccion?.HayOtros);
    }

    [Fact]
    public void SinRecordadoUsaElPrimeroQueSeConecto()
    {
        var eleccion = EquipoElegido.Elegir([Fantasma, Poco, Tablet], null);

        Assert.Equal(Poco, eleccion?.Equipo);
        Assert.False(eleccion?.Sustituto);
        Assert.True(eleccion?.HayOtros);
    }

    [Fact]
    public void SiElRecordadoNoEstaUsaElOtroComoSustituto() // pregunta 2 de §1.8
    {
        var eleccion = EquipoElegido.Elegir([Tablet], "35c3c100");

        Assert.Equal(Tablet, eleccion?.Equipo);
        Assert.True(eleccion?.Sustituto);
    }

    [Fact]
    public void NoEligeNoAutorizadosNiAndroidViejoNiOffline()
    {
        DeviceInfo noAutorizado = new("a", "a", null, DeviceState.Unauthorized);
        DeviceInfo viejo = new("b", "b", 9, DeviceState.Ready);

        Assert.Null(EquipoElegido.Elegir([noAutorizado, viejo, Fantasma], null));
        Assert.Equal(Poco, EquipoElegido.Elegir([noAutorizado, viejo, Poco], "a")?.Equipo);
    }

    [Fact]
    public void UnEquipoSinVersionConocidaTodaviaSeIntenta() =>
        Assert.True(EquipoElegido.Compatible(new DeviceInfo("x", "x", null, DeviceState.Ready)));

    [Fact]
    public void VisiblesQuitaLasEntradasOffline() // RF-E1.5
    {
        var visibles = EquipoElegido.Visibles([Fantasma, Poco, new DeviceInfo("a", "a", null, DeviceState.Unauthorized)]);

        Assert.Equal(["35c3c100", "a"], visibles.Select(d => d.Serial));
    }
}
