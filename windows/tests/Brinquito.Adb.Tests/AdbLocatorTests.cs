namespace Brinquito.Adb.Tests;

/// <summary>T3.1: dónde se busca adb.exe y en qué orden (RF-1.1).</summary>
public class AdbLocatorTests
{
    private static readonly char S = Path.PathSeparator;

    private static AdbLocator Con(HashSet<string> archivos, Dictionary<string, string> variables) =>
        new(archivos.Contains, n => variables.GetValueOrDefault(n));

    [Fact]
    public void PrimeroLaRutaDelUsuario()
    {
        var usuario = Path.Combine("D:", "herramientas", "adb.exe");
        var enPath = Path.Combine("C:", "sdk", "adb.exe");
        var locator = Con([usuario, enPath], new() { ["PATH"] = Path.Combine("C:", "sdk") });

        Assert.Equal(usuario, locator.Buscar(usuario));
    }

    [Fact]
    public void LaRutaDelUsuarioPuedeSerLaCarpeta()
    {
        var carpeta = Path.Combine("D:", "herramientas");
        var locator = Con([Path.Combine(carpeta, "adb.exe")], []);

        Assert.Equal(Path.Combine(carpeta, "adb.exe"), locator.Buscar(carpeta));
    }

    [Fact]
    public void LuegoElPath()
    {
        var b = Path.Combine("herramientas", "b");
        var locator = Con([Path.Combine(b, "adb.exe")], new() { ["PATH"] = $"otra{S}\"{b}\"{S} " });

        Assert.Equal(Path.Combine(b, "adb.exe"), locator.Buscar());
    }

    [Fact]
    public void LuegoElSdkDeAndroidHome()
    {
        var sdk = Path.Combine("C:", "Android");
        var locator = Con([Path.Combine(sdk, "platform-tools", "adb.exe")], new() { ["ANDROID_HOME"] = sdk });

        Assert.Equal(Path.Combine(sdk, "platform-tools", "adb.exe"), locator.Buscar());
    }

    [Fact]
    public void LuegoElSdkDeAndroidStudio()
    {
        var local = Path.Combine("C:", "Users", "Mharco", "AppData", "Local");
        var esperado = Path.Combine(local, "Android", "Sdk", "platform-tools", "adb.exe");
        var locator = Con([esperado], new() { ["LOCALAPPDATA"] = local });

        Assert.Equal(esperado, locator.Buscar());
    }

    [Fact]
    public void AlFinalLaCarpetaDeLaGuiaDelPrototipo()
    {
        var esperado = Path.Combine("C:\\platform-tools", "adb.exe");
        var locator = Con([esperado], []);

        Assert.Equal(esperado, locator.Buscar());
    }

    [Fact]
    public void SiNoEstaDevuelveNullYHayUnaFraseQueExplicaQueHacer()
    {
        Assert.Null(Con([], new() { ["PATH"] = "otra" }).Buscar());
        Assert.Contains("Platform-Tools", AdbLocator.ComoInstalar, StringComparison.Ordinal);
    }

    [Fact]
    public void ElDelSistemaNoFalla() => Assert.NotNull(AdbLocator.DelSistema().Candidatos(null).ToList());
}
