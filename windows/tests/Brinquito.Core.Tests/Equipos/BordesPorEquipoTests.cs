using Brinquito.Core.Equipos;
using Brinquito.Core.Modelo;

namespace Brinquito.Core.Tests.Equipos;

/// <summary>El borde de salto se guarda por equipo (RF-E3, RF-2.3).</summary>
public class BordesPorEquipoTests
{
    [Fact]
    public void UnEquipoNuevoUsaElBordePorDefecto()
    {
        var bordes = new BordesPorEquipo(JumpEdge.Left);

        Assert.Equal(JumpEdge.Left, bordes.De("nuevo"));
    }

    [Fact]
    public void CadaEquipoRecuerdaElSuyo()
    {
        var bordes = new BordesPorEquipo(JumpEdge.Right);
        bordes.Poner("poco", JumpEdge.Right);
        bordes.Poner("tablet", JumpEdge.Left);

        Assert.Equal(JumpEdge.Right, bordes.De("poco"));
        Assert.Equal(JumpEdge.Left, bordes.De("tablet"));
        Assert.Equal(2, bordes.Todos.Count);
    }

    [Fact]
    public void SeCargaDeLosAjustesGuardados()
    {
        var bordes = new BordesPorEquipo(JumpEdge.Right, new Dictionary<string, JumpEdge> { ["tablet"] = JumpEdge.Top });

        Assert.Equal(JumpEdge.Top, bordes.De("tablet"));
        Assert.Equal(JumpEdge.Right, bordes.De("otro"));
    }

    [Fact]
    public void CambiarElPorDefectoSoloAfectaALosNuevos()
    {
        var bordes = new BordesPorEquipo(JumpEdge.Right);
        bordes.Poner("poco", JumpEdge.Right);

        bordes.PorDefecto = JumpEdge.Bottom;

        Assert.Equal(JumpEdge.Bottom, bordes.De("nuevo"));
        Assert.Equal(JumpEdge.Right, bordes.De("poco"));
    }
}
