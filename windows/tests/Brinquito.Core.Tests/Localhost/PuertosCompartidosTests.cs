using Brinquito.Core.Localhost;

namespace Brinquito.Core.Tests.Localhost;

/// <summary>Qué reenvíos crear y quitar en cada equipo (RF-E4, specs/hito-equipos.md §2.3).</summary>
public class PuertosCompartidosTests
{
    private static readonly IReadOnlyList<ReenvioInverso> Nada = [];

    private static Dictionary<string, IReadOnlyList<ReenvioInverso>> Equipos(params (string Serial, ReenvioInverso[] Hay)[] equipos) =>
        equipos.ToDictionary(e => e.Serial, e => (IReadOnlyList<ReenvioInverso>)e.Hay);

    private static ReenvioInverso Igual(int p) => new($"tcp:{p}", $"tcp:{p}");

    [Fact]
    public void CreaCadaPuertoEnTodosLosEquipos() // RF-E4.2, pregunta 1: a todos
    {
        var plan = PuertosCompartidos.Comparar([5500, 3000], Equipos(("poco", []), ("tablet", [])), []);

        Assert.Equal(
            [new("poco", 5500), new("poco", 3000), new("tablet", 5500), new("tablet", 3000)],
            plan.Crear);
        Assert.Empty(plan.Quitar);
        Assert.Empty(plan.Conflictos);
    }

    [Fact]
    public void NoDuplicaLoQueYaEstaYLoAdopta() // RF-E4.5: hecho a mano igual
    {
        var plan = PuertosCompartidos.Comparar([5500], Equipos(("poco", [Igual(5500)])), []);

        Assert.Empty(plan.Crear);
        Assert.Equal([new PuertoEnEquipo("poco", 5500)], plan.Adoptar);
    }

    [Fact]
    public void LoQueYaEsPropioNoSeVuelveAAdoptar()
    {
        var plan = PuertosCompartidos.Comparar([5500], Equipos(("poco", [Igual(5500)])), [new("poco", 5500)]);

        Assert.Empty(plan.Crear);
        Assert.Empty(plan.Adoptar);
    }

    [Fact]
    public void NoPisaElReenvioDeOtraHerramienta() // RF-E4.5
    {
        var plan = PuertosCompartidos.Comparar([8081], Equipos(("poco", [new("tcp:8081", "tcp:9000")])), []);

        Assert.Empty(plan.Crear);
        var conflicto = Assert.Single(plan.Conflictos);
        Assert.Equal(new PuertoEnEquipo("poco", 8081), conflicto.Donde);
        Assert.Equal("tcp:9000", conflicto.Destino);
    }

    [Fact]
    public void QuitaSoloLoPropioQueYaNoSeComparte() // RF-E4.6
    {
        var plan = PuertosCompartidos.Comparar(
            [5500],
            Equipos(("poco", [Igual(5500), Igual(3000), Igual(8081)])),
            [new("poco", 5500), new("poco", 3000)]);

        Assert.Equal([new PuertoEnEquipo("poco", 3000)], plan.Quitar);
        Assert.Empty(plan.Crear);
    }

    [Fact]
    public void LoPropioQueYaNoExisteNoSeQuita()
    {
        var plan = PuertosCompartidos.Comparar([], Equipos(("poco", [])), [new("poco", 3000)]);

        Assert.Empty(plan.Quitar);
    }

    [Fact]
    public void UnPropioQueAhoraApuntaAOtroLadoNoSeQuita()
    {
        var plan = PuertosCompartidos.Comparar([], Equipos(("poco", [new("tcp:3000", "tcp:4000")])), [new("poco", 3000)]);

        Assert.Empty(plan.Quitar);
    }

    [Fact]
    public void ReconoceReenviosConMayusculasOEspacios() =>
        Assert.Empty(PuertosCompartidos.Comparar([5500], Equipos(("poco", [new(" TCP:5500", "tcp:5500 ")])), [new("poco", 5500)]).Crear);

    [Theory]
    [InlineData("5500", 5500)]
    [InlineData(" 1 ", 1)]
    [InlineData("65535", 65535)]
    public void AceptaPuertosValidos(string texto, int esperado)
    {
        Assert.Null(PuertosCompartidos.Validar(texto, out var puerto));
        Assert.Equal(esperado, puerto);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("65536")]
    [InlineData("-3")]
    [InlineData("abc")]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("55 00")]
    public void RechazaPuertosInvalidos(string? texto)
    {
        Assert.Equal("Escribe un número de puerto entre 1 y 65535.", PuertosCompartidos.Validar(texto, out _));
    }
}
