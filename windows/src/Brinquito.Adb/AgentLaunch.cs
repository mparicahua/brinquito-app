namespace Brinquito.Adb;

/// <summary>
/// Datos fijos para copiar e iniciar el agente en el dispositivo (design.md §5.1).
/// Los mismos valores usa el agente en Kotlin; si cambian aquí, cambian allá.
/// </summary>
public static class AgentLaunch
{
    /// <summary>Dónde se copia el agente. <c>/data/local/tmp</c> es escribible por el usuario <c>shell</c>.</summary>
    public const string RemoteJarPath = "/data/local/tmp/brinquito-agente.jar";

    /// <summary>Clase principal del agente, que se ejecuta con <c>app_process</c>.</summary>
    public const string MainClass = "dev.brinquito.agente.Main";

    /// <summary>Nombre del socket local abstracto donde escucha el agente (ADR 0005).</summary>
    public const string SocketName = "brinquito";

    /// <summary>Versión mínima de Android (RNF-6, ADR 0002).</summary>
    public const int MinimumAndroidVersion = 10;
}
