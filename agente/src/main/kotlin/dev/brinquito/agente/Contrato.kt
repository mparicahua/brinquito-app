package dev.brinquito.agente

/**
 * Datos que la PC y el agente comparten (design.md §5.1). La app de Windows tiene los mismos valores en
 * `AgentLaunch.cs`, y una prueba de C# lee este archivo para que no se desalineen.
 */
object Contrato {
    /** Nombre del socket local abstracto donde escucha el agente (ADR 0005). */
    const val NOMBRE_SOCKET = "brinquito"

    /** Dónde la PC copia el agente. */
    const val RUTA_JAR = "/data/local/tmp/brinquito-agente.jar"

    /** Versión mínima de Android (RNF-6, ADR 0002). */
    const val ANDROID_MINIMO = 10

    /** Versión del protocolo de design.md §6. Cambia cuando cambia algún mensaje. */
    const val VERSION_PROTOCOLO = 1
}
