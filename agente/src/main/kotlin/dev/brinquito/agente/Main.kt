package dev.brinquito.agente

import dev.brinquito.agente.portapapeles.PortapapelesAndroid
import dev.brinquito.agente.portapapeles.PortapapelesEnSegundoPlano
import dev.brinquito.agente.portapapeles.SincroDelAgente
import dev.brinquito.agente.servidor.MouseUhid
import dev.brinquito.agente.servidor.Servidor
import dev.brinquito.agente.servidor.Sesion
import dev.brinquito.agente.servidor.SocketLocal
import dev.brinquito.agente.servidor.TecladoUhid
import kotlin.concurrent.thread
import kotlin.system.exitProcess

/**
 * Punto de entrada del agente (design.md §5.1). La PC lo lanza con
 * `CLASSPATH=/data/local/tmp/brinquito-agente.jar app_process / dev.brinquito.agente.Main <versión>`.
 *
 * Escucha en el socket local `brinquito`, atiende **una** conexión y termina. Siempre quita el mouse virtual al
 * salir, también si lo matan (`pkill`) o se corta el cable.
 */
object Main {
    /** Línea que la PC espera en la salida para saber que ya puede conectarse. */
    const val LINEA_ESCUCHANDO = "brinquito: escuchando"

    @JvmStatic
    fun main(args: Array<String>) {
        val version = args.firstOrNull()?.toIntOrNull()
        if (version != Contrato.VERSION_PROTOCOLO) {
            println("brinquito: la PC pide el protocolo v$version y este agente es v${Contrato.VERSION_PROTOCOLO}.")
            exitProcess(3)
        }

        val mouse = MouseUhid()
        val teclado = TecladoUhid()
        Runtime.getRuntime().addShutdownHook(
            thread(start = false) {
                teclado.destruir()
                mouse.destruir()
            },
        )

        val servidor =
            try {
                SocketLocal.escuchar(Contrato.NOMBRE_SOCKET)
            } catch (e: Exception) {
                println("brinquito: no pude abrir el socket ${Contrato.NOMBRE_SOCKET}: ${e.cause ?: e}")
                exitProcess(4)
            }
        println(LINEA_ESCUCHANDO)
        System.out.flush()

        val conexion = servidor.aceptar()
        servidor.close()
        val sesion =
            Sesion(
                mouse,
                { System.nanoTime() / 1000 },
                android = versionDeAndroid(),
                teclado = teclado,
                portapapeles = PortapapelesEnSegundoPlano(SincroDelAgente(PortapapelesAndroid())),
            )
        conexion.use { Servidor.atender(it.entrada, it.salida, sesion) }
        println("brinquito: conexión cerrada")
        exitProcess(0)
    }

    /** Versión mayor de Android (por ejemplo 15), leída por reflexión de `android.os.Build.VERSION.RELEASE`. */
    private fun versionDeAndroid(): Int =
        runCatching {
            val release = Class.forName("android.os.Build\$VERSION").getField("RELEASE").get(null) as String
            release.substringBefore('.').toInt()
        }.getOrDefault(0)
}
