using System.Globalization;

namespace Brinquito.App;

/// <summary>
/// Registro de lo que pasa, en <c>%LOCALAPPDATA%\Brinquito\brinquito.log</c>, para diagnosticar una prueba en los
/// equipos. Solo estados y errores: nunca lo que se escribe ni la pantalla (RNF-8).
/// </summary>
internal static class Registro
{
    private const long TamanoMaximo = 1_000_000;
    private static readonly Lock Candado = new();

    public static string Archivo { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Brinquito", "brinquito.log");

    public static void Escribir(string linea)
    {
        lock (Candado)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Archivo)!);
                if (File.Exists(Archivo) && new FileInfo(Archivo).Length > TamanoMaximo)
                {
                    File.Move(Archivo, Archivo + ".1", overwrite: true);
                }

                File.AppendAllText(Archivo, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture) + "  " + linea + Environment.NewLine);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // Sin registro se puede seguir.
            }
        }
    }
}
