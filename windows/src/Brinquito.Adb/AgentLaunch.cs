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
    public const int MinimumAndroidVersion = Brinquito.Core.Modelo.Requisitos.AndroidMinimo;

    /// <summary>Línea que el agente escribe cuando ya escucha en el socket (<c>Main.LINEA_ESCUCHANDO</c>).</summary>
    public const string ListeningLine = "brinquito: escuchando";

    /// <summary>Comando de <c>adb shell</c> que inicia el agente (design.md §5.1).</summary>
    public static string StartCommand =>
        $"CLASSPATH={RemoteJarPath} app_process / {MainClass} {Brinquito.Core.Protocolo.ProtocolVersion.Actual}";

    /// <summary>
    /// Comando que cierra un agente viejo que haya quedado escuchando. El patrón lleva <c>[M]</c> para que no
    /// coincida con la línea del propio shell que corre <c>pkill</c>.
    /// </summary>
    public const string KillCommand = "pkill -f 'dev.brinquito.agente.[M]ain'";
}
