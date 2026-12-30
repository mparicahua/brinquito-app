using Brinquito.Testing;

namespace Brinquito.Adb.Tests;

/// <summary>
/// La PC y el agente (Kotlin) tienen que estar de acuerdo en dónde vive el agente y cómo se llama su socket.
/// Esta prueba lee el código del agente para que un cambio en un lado sin el otro rompa el CI.
/// </summary>
public class ContratoConElAgenteTests
{
    private static readonly string Contrato = File.ReadAllText(
        RepoRoot.Combine("agente", "src", "main", "kotlin", "dev", "brinquito", "agente", "Contrato.kt"));

    [Fact]
    public void ElNombreDelSocketCoincide() =>
        Assert.Contains($"NOMBRE_SOCKET = \"{AgentLaunch.SocketName}\"", Contrato, StringComparison.Ordinal);

    [Fact]
    public void LaRutaDelJarCoincide() =>
        Assert.Contains($"RUTA_JAR = \"{AgentLaunch.RemoteJarPath}\"", Contrato, StringComparison.Ordinal);

    [Fact]
    public void LaVersionMinimaDeAndroidCoincide() =>
        Assert.Contains($"ANDROID_MINIMO = {AgentLaunch.MinimumAndroidVersion}", Contrato, StringComparison.Ordinal);

    [Fact]
    public void LaClasePrincipalExiste()
    {
        var partes = AgentLaunch.MainClass.Split('.');
        var archivo = RepoRoot.Combine(["agente", "src", "main", "kotlin", .. partes[..^1], partes[^1] + ".kt"]);

        Assert.True(File.Exists(archivo), $"No existe {archivo}");
    }
}
