using Brinquito.Core.Logica;
using Microsoft.Extensions.Time.Testing;

namespace Brinquito.Core.Tests.Logica;

/// <summary>El registro dice cuándo el hilo de la interfaz deja de responder y cuándo vuelve.</summary>
public class VigiaDeInterfazTests
{
    private readonly FakeTimeProvider _tiempo = new();

    [Fact]
    public void PideUnLatidoYNoOtroMientrasElPrimeroEstePendiente()
    {
        var vigia = new VigiaDeInterfaz(_tiempo);

        Assert.Equal((true, null), vigia.Revisar());
        _tiempo.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal((false, null), vigia.Revisar());
    }

    [Fact]
    public void ConLaInterfazAlDiaNuncaAvisa()
    {
        var vigia = new VigiaDeInterfaz(_tiempo);

        for (var i = 0; i < 10; i++)
        {
            Assert.True(vigia.Revisar().MandarLatido);
            _tiempo.Advance(TimeSpan.FromMilliseconds(40));
            Assert.Null(vigia.Latido());
            _tiempo.Advance(TimeSpan.FromSeconds(1));
        }
    }

    [Fact]
    public void AvisaUnaSolaVezCuandoElLatidoPasaDelLimiteYDiceElUltimoPaso()
    {
        var vigia = new VigiaDeInterfaz(_tiempo);
        vigia.Revisar();
        vigia.Paso = "zona: revisar el borde";

        _tiempo.Advance(VigiaDeInterfaz.Limite - TimeSpan.FromMilliseconds(1));
        Assert.Null(vigia.Revisar().Aviso);
        _tiempo.Advance(TimeSpan.FromMilliseconds(1));
        Assert.Equal("La interfaz no responde desde hace 3.0 s (último paso: zona: revisar el borde).", vigia.Revisar().Aviso);
        _tiempo.Advance(TimeSpan.FromSeconds(5));
        Assert.Null(vigia.Revisar().Aviso);
    }

    [Fact]
    public void CuandoLaInterfazVuelveLoDiceYEmpiezaDeNuevo()
    {
        var vigia = new VigiaDeInterfaz(_tiempo);
        vigia.Revisar();
        _tiempo.Advance(TimeSpan.FromSeconds(4));
        vigia.Revisar();
        _tiempo.Advance(TimeSpan.FromSeconds(2.5));

        Assert.Equal("La interfaz volvió a responder después de 6.5 s.", vigia.Latido());
        Assert.True(vigia.Revisar().MandarLatido);
        Assert.Null(vigia.Latido());
    }

    [Fact]
    public void UnLatidoSinPedidoNoHaceNada()
    {
        var vigia = new VigiaDeInterfaz(_tiempo);

        Assert.Null(vigia.Latido());
        Assert.Equal("arranque", vigia.Paso);
    }
}
