using Brinquito.Core.Modelo;
using Brinquito.Testing;

namespace Brinquito.Core.Tests;

/// <summary>
/// El núcleo es C# puro (ADR 0004): sin Windows, sin red, sin ADB y sin paquetes NuGet.
/// Si alguna de estas pruebas falla, alguien metió una dependencia que no va en el núcleo.
/// </summary>
public class ReglasDeArquitecturaTests
{
    private static readonly string[] Prohibidos =
    [
        "System.Windows",
        "System.Drawing",
        "System.Net",
        "Microsoft.Win32",
        "Brinquito.Adb",
        "Brinquito.Windows",
        "Brinquito.App",
        "AdvancedSharpAdbClient",
    ];

    [Fact]
    public void ElNucleoSoloUsaEnsambladosDeLaBibliotecaBase()
    {
        var referencias = AssemblyRules.ReferencedNames(typeof(JumpEdge).Assembly);

        // "netstandard" también es biblioteca base; lo añade coverlet al medir la cobertura.
        Assert.All(referencias, nombre => Assert.True(
            nombre is "System" or "netstandard" || nombre.StartsWith("System.", StringComparison.Ordinal),
            $"Brinquito.Core usa {nombre}, que no es de la biblioteca base de .NET."));
    }

    [Fact]
    public void ElNucleoNoUsaWindowsNiRedNiAdb()
    {
        var referencias = AssemblyRules.ReferencedNames(typeof(JumpEdge).Assembly);

        var prohibidas = referencias.Where(r => Prohibidos.Any(p => r.StartsWith(p, StringComparison.Ordinal)));
        Assert.Empty(prohibidas);
    }

    [Fact]
    public void ElProyectoDelNucleoNoTienePaquetesNiReferenciasAOtrosProyectos()
    {
        var csproj = RepoRoot.Combine("windows", "src", "Brinquito.Core", "Brinquito.Core.csproj");

        Assert.Empty(AssemblyRules.ProjectItems(csproj, "PackageReference"));
        Assert.Empty(AssemblyRules.ProjectItems(csproj, "ProjectReference"));
    }

    [Fact]
    public void ElNucleoApuntaANetSinWindows()
    {
        var csproj = File.ReadAllText(RepoRoot.Combine("windows", "src", "Brinquito.Core", "Brinquito.Core.csproj"));

        Assert.Contains("<TargetFramework>net10.0</TargetFramework>", csproj, StringComparison.Ordinal);
        Assert.DoesNotContain("UseWindowsForms", csproj, StringComparison.Ordinal);
    }
}
