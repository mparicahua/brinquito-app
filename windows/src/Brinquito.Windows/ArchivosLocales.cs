using Brinquito.Core.Archivos;

namespace Brinquito.Windows;

/// <summary>
/// Lee del disco de la PC lo que el usuario soltó o eligió (hito 4, RF-A1, RF-A2, RF-A3.5): archivos sueltos y
/// carpetas con todo lo que tienen. Se saltan los archivos ocultos y de sistema (como <c>desktop.ini</c>) y los
/// accesos directos a otras carpetas. Lo que no se puede leer se anota por su nombre (RF-A7.2).
/// </summary>
public static class ArchivosLocales
{
    private static readonly EnumerationOptions Opciones = new()
    {
        RecurseSubdirectories = false,
        IgnoreInaccessible = false,
        AttributesToSkip = FileAttributes.Hidden | FileAttributes.System | FileAttributes.ReparsePoint,
    };

    /// <summary>Los elementos en orden (cada carpeta antes que su contenido) y los nombres que no se pudieron leer.</summary>
    public static (IReadOnlyList<ElementoLocal> Elementos, IReadOnlyList<string> NoLeidos) Leer(IEnumerable<string> rutas)
    {
        ArgumentNullException.ThrowIfNull(rutas);
        var elementos = new List<ElementoLocal>();
        var noLeidos = new List<string>();
        foreach (var ruta in rutas)
        {
            try
            {
                if (File.Exists(ruta))
                {
                    var info = new FileInfo(ruta);
                    elementos.Add(new ElementoLocal(info.FullName, info.Name, info.Length, info.LastWriteTime));
                }
                else if (Directory.Exists(ruta))
                {
                    var carpeta = new DirectoryInfo(ruta);
                    Recorrer(carpeta, carpeta.Name, elementos, noLeidos);
                }
                else
                {
                    noLeidos.Add(Path.GetFileName(ruta));
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                noLeidos.Add(Path.GetFileName(ruta.TrimEnd('\\', '/')));
            }
        }

        return (elementos, noLeidos);
    }

    /// <summary>Abre un archivo para copiarlo, dejando que otros programas lo sigan usando.</summary>
    public static Stream Abrir(string ruta) =>
        new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 16, useAsync: true);

    private static void Recorrer(DirectoryInfo carpeta, string relativa, List<ElementoLocal> elementos, List<string> noLeidos)
    {
        elementos.Add(new ElementoLocal(carpeta.FullName, relativa, 0, carpeta.LastWriteTime, EsCarpeta: true));
        FileSystemInfo[] contenido;
        try
        {
            contenido = [.. carpeta.EnumerateFileSystemInfos("*", Opciones)];
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            noLeidos.Add(relativa);
            return;
        }

        foreach (var item in contenido.OrderBy(i => i.Name, StringComparer.CurrentCultureIgnoreCase))
        {
            var ruta = relativa + "/" + item.Name;
            if (item is DirectoryInfo sub)
            {
                Recorrer(sub, ruta, elementos, noLeidos);
            }
            else if (item is FileInfo archivo)
            {
                elementos.Add(new ElementoLocal(archivo.FullName, ruta, archivo.Length, archivo.LastWriteTime));
            }
        }
    }
}
