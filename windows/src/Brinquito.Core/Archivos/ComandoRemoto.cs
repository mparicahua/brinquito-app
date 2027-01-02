using System.Globalization;

namespace Brinquito.Core.Archivos;

/// <summary>
/// Los comandos de shell que se mandan al celular para los archivos (specs/hito4-archivos.md §2.1) y la lectura de
/// su salida. Todo nombre va entre comillas simples escapadas, así un nombre con espacios, comillas, <c>ñ</c>,
/// emojis o <c>$</c> no rompe el comando ni ejecuta nada (RNF-A5).
/// </summary>
public static class ComandoRemoto
{
    /// <summary>El texto entre comillas simples para <c>sh</c>: <c>l'año</c> → <c>'l'\''año'</c>.</summary>
    public static string Citar(string texto)
    {
        ArgumentNullException.ThrowIfNull(texto);
        if (texto.Contains('\0', StringComparison.Ordinal))
        {
            throw new ArgumentException("Un nombre no puede tener el carácter nulo.", nameof(texto));
        }

        return "'" + texto.Replace("'", "'\\''", StringComparison.Ordinal) + "'";
    }

    /// <summary>Crea la carpeta y las de arriba si faltan.</summary>
    public static string CrearCarpeta(string ruta) => "mkdir -p " + Citar(ruta);

    /// <summary>Lista los nombres de una carpeta, uno por línea, incluidos los ocultos (sin error si no existe).</summary>
    public static string Listar(string carpeta) => "ls -1a " + Citar(carpeta) + " 2>/dev/null";

    /// <summary>Espacio de la partición de la carpeta, en bloques de 1 KB.</summary>
    public static string EspacioLibre(string carpeta) => "df -k " + Citar(carpeta) + " 2>/dev/null";

    /// <summary>Renombra el temporal al nombre final (RF-A3.6).</summary>
    public static string Renombrar(string de, string a) => "mv " + Citar(de) + " " + Citar(a);

    /// <summary>Borra un archivo (el temporal de una copia cancelada o cortada, RF-A4.3).</summary>
    public static string Borrar(string ruta) => "rm -f " + Citar(ruta);

    /// <summary>
    /// Pide a MediaStore que registre el archivo para que salga en la Galería (R-A1). En la Galaxy Tab S10 FE hizo
    /// falta; en el POCO no estorba (docs/pruebas-hito4.md, PA0.2b).
    /// </summary>
    public static string Registrar(string ruta) => "content call --uri content://media --method scan_file --arg " + Citar(ruta);

    /// <summary>Los nombres de la salida de <see cref="Listar"/>, sin <c>.</c> ni <c>..</c>.</summary>
    public static IReadOnlyList<string> LeerNombres(string salida)
    {
        ArgumentNullException.ThrowIfNull(salida);
        return [.. salida.Split('\n').Select(l => l.TrimEnd('\r')).Where(l => l.Length > 0 && l is not "." and not "..")];
    }

    /// <summary>
    /// Bytes libres según la salida de <see cref="EspacioLibre"/> (columna <c>Available</c> de la última línea), o
    /// <c>null</c> si no se entiende.
    /// </summary>
    public static long? LeerEspacioLibre(string salida)
    {
        ArgumentNullException.ThrowIfNull(salida);
        var lineas = salida.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
        if (lineas.Count < 2)
        {
            return null;
        }

        var columnas = lineas[^1].Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return columnas.Length >= 4 && long.TryParse(columnas[3], NumberStyles.None, CultureInfo.InvariantCulture, out var kb)
            ? kb * 1024
            : null;
    }
}
