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
    public void LaLineaDeEscuchaCoincide()
    {
        var main = File.ReadAllText(RepoRoot.Combine("agente", "src", "main", "kotlin", "dev", "brinquito", "agente", "Main.kt"));

        Assert.Contains($"LINEA_ESCUCHANDO = \"{AgentLaunch.ListeningLine}\"", main, StringComparison.Ordinal);
    }

    [Fact]
    public void LosCodigosDeErrorCoinciden()
    {
        var mensajes = File.ReadAllText(RepoRoot.Combine("agente", "src", "main", "kotlin", "dev", "brinquito", "agente", "protocolo", "Mensaje.kt"));

        foreach (var codigo in Enum.GetValues<Brinquito.Core.Protocolo.CodigoError>())
        {
            var nombre = string.Concat(codigo.ToString().Select((c, i) => i > 0 && char.IsUpper(c) ? "_" + c : c.ToString())).ToUpperInvariant();
            Assert.Contains($"{nombre} = {(byte)codigo}", mensajes, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void ElComandoDeArranqueUsaLaRutaLaClaseYLaVersion() =>
        Assert.Equal(
            $"CLASSPATH={AgentLaunch.RemoteJarPath} app_process / {AgentLaunch.MainClass} {Brinquito.Core.Protocolo.ProtocolVersion.Actual}",
            AgentLaunch.StartCommand);

    [Fact]
    public void LaVersionDelProtocoloCoincide() =>
        Assert.Contains($"VERSION_PROTOCOLO = {Brinquito.Core.Protocolo.ProtocolVersion.Actual}", Contrato, StringComparison.Ordinal);

    [Fact]
    public void LaClasePrincipalExiste()
    {
        var partes = AgentLaunch.MainClass.Split('.');
        var archivo = RepoRoot.Combine(["agente", "src", "main", "kotlin", .. partes[..^1], partes[^1] + ".kt"]);

        Assert.True(File.Exists(archivo), $"No existe {archivo}");
    }
}
