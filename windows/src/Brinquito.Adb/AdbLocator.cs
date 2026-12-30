namespace Brinquito.Adb;

/// <summary>
/// Busca <c>adb.exe</c> (RF-1.1): primero la ruta que eligió el usuario, luego el <c>PATH</c>, luego las carpetas
/// típicas del Android SDK y la carpeta <c>C:\platform-tools</c> que usa docs/prototipo-uhid.md.
/// </summary>
public sealed class AdbLocator
{
    /// <summary>Qué hacer si no está, en una frase (RF-1.1, RF-8.3).</summary>
    public const string ComoInstalar =
        "No encontré adb.exe. Descarga Android SDK Platform-Tools (developer.android.com/tools/releases/platform-tools) y descomprímelo en C:\\platform-tools.";

    private readonly Func<string, bool> _existe;
    private readonly Func<string, string?> _variable;
    private readonly string _nombre;

    /// <param name="existe">Si existe un archivo (en las pruebas, un sistema de archivos falso).</param>
    /// <param name="variable">Lee una variable de entorno.</param>
    /// <param name="nombre">Nombre del ejecutable: <c>adb.exe</c> en Windows, <c>adb</c> en otros sistemas.</param>
    public AdbLocator(Func<string, bool> existe, Func<string, string?> variable, string nombre = "adb.exe")
    {
        ArgumentNullException.ThrowIfNull(existe);
        ArgumentNullException.ThrowIfNull(variable);
        _existe = existe;
        _variable = variable;
        _nombre = nombre;
    }

    /// <summary>El de la computadora actual.</summary>
    public static AdbLocator DelSistema() =>
        new(File.Exists, Environment.GetEnvironmentVariable, OperatingSystem.IsWindows() ? "adb.exe" : "adb");

    /// <summary>Lugares donde se busca, en orden.</summary>
    public IEnumerable<string> Candidatos(string? rutaDelUsuario)
    {
        if (!string.IsNullOrWhiteSpace(rutaDelUsuario))
        {
            yield return rutaDelUsuario.EndsWith(_nombre, StringComparison.OrdinalIgnoreCase)
                ? rutaDelUsuario
                : Path.Combine(rutaDelUsuario, _nombre);
        }

        foreach (var carpeta in (_variable("PATH") ?? string.Empty).Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            yield return Path.Combine(carpeta.Trim('"'), _nombre);
        }

        foreach (var sdk in new[] { _variable("ANDROID_HOME"), _variable("ANDROID_SDK_ROOT") })
        {
            if (!string.IsNullOrWhiteSpace(sdk))
            {
                yield return Path.Combine(sdk, "platform-tools", _nombre);
            }
        }

        if (_variable("LOCALAPPDATA") is { Length: > 0 } local)
        {
            yield return Path.Combine(local, "Android", "Sdk", "platform-tools", _nombre);
        }

        yield return Path.Combine("C:\\platform-tools", _nombre);
    }

    /// <summary>La primera ruta que existe, o <c>null</c>.</summary>
    public string? Buscar(string? rutaDelUsuario = null) => Candidatos(rutaDelUsuario).FirstOrDefault(_existe);
}
