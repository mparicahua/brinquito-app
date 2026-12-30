using System.Reflection;
using System.Xml.Linq;

namespace Brinquito.Testing;

/// <summary>Ayudas para las pruebas de reglas de arquitectura (ADR 0004).</summary>
internal static class AssemblyRules
{
    /// <summary>Nombres de los ensamblados que usa <paramref name="assembly"/>.</summary>
    public static IReadOnlyList<string> ReferencedNames(Assembly assembly) =>
        [.. assembly.GetReferencedAssemblies().Select(a => a.Name ?? string.Empty)];

    /// <summary>Referencias que el archivo .csproj declara (Include de cada elemento).</summary>
    public static IReadOnlyList<string> ProjectItems(string csprojPath, string itemName) =>
        [.. XDocument.Load(csprojPath).Descendants(itemName).Select(e => (string?)e.Attribute("Include") ?? string.Empty)];

    /// <summary>Nombres de archivo de los proyectos referenciados (las rutas del .csproj usan \, también en Linux).</summary>
    public static IReadOnlyList<string> ProjectReferenceNames(string csprojPath) =>
        [.. ProjectItems(csprojPath, "ProjectReference").Select(r => System.IO.Path.GetFileName(r.Replace('\\', '/')))];
}
