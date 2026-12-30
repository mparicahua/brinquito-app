using Brinquito.Testing;

namespace Brinquito.Adb.Tests;

/// <summary>El adaptador ADB depende del núcleo, nunca de Windows ni de la app (ADR 0004).</summary>
public class ReglasDeArquitecturaTests
{
    [Fact]
    public void ElAdaptadorAdbNoUsaWindowsNiLaApp()
    {
        var referencias = AssemblyRules.ReferencedNames(typeof(AgentLaunch).Assembly);

        string[] prohibidos = ["System.Windows", "System.Drawing", "Brinquito.Windows", "Brinquito.App"];
        Assert.DoesNotContain(referencias, r => prohibidos.Any(p => r.StartsWith(p, StringComparison.Ordinal)));
    }

    [Fact]
    public void ElAdaptadorAdbSoloReferenciaAlNucleo()
    {
        var csproj = RepoRoot.Combine("windows", "src", "Brinquito.Adb", "Brinquito.Adb.csproj");

        var proyectos = AssemblyRules.ProjectReferenceNames(csproj);
        Assert.Equal(["Brinquito.Core.csproj"], proyectos);
    }

    [Fact]
    public void ElAdaptadorDeWindowsNoReferenciaAlAdaptadorAdb()
    {
        var csproj = RepoRoot.Combine("windows", "src", "Brinquito.Windows", "Brinquito.Windows.csproj");

        var proyectos = AssemblyRules.ProjectReferenceNames(csproj);
        Assert.Equal(["Brinquito.Core.csproj"], proyectos);
    }
}
