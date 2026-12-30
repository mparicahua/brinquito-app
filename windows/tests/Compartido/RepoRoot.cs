namespace Brinquito.Testing;

/// <summary>Encuentra la raíz del repositorio para las pruebas que leen archivos del proyecto.</summary>
internal static class RepoRoot
{
    public static string Path { get; } = Find();

    public static string Combine(params string[] parts) => System.IO.Path.Combine([Path, .. parts]);

    private static string Find()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (Directory.Exists(System.IO.Path.Combine(dir.FullName, "specs"))
                && Directory.Exists(System.IO.Path.Combine(dir.FullName, "windows")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new InvalidOperationException("No se encontró la raíz del repositorio desde " + AppContext.BaseDirectory);
    }
}
