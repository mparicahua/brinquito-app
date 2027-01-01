package dev.brinquito.agente.prototipo

import dev.brinquito.agente.portapapeles.PortapapelesAndroid
import kotlin.system.exitProcess

/**
 * Prueba rápida del portapapeles (tarea T11.1, riesgo primero del hito 3): escribe un texto en el portapapeles del
 * celular, espera a que Mharco copie algo y lo lee, midiendo cada llamada. Guía en docs/probar-hito3.md §1.
 *
 * Uso: `app_process / dev.brinquito.agente.prototipo.PruebaPortapapeles [segundos de espera]` (por defecto 30).
 */
object PruebaPortapapeles {
    /** Lo que se escribe en el celular: tildes, ñ, un emoji y dos líneas. */
    const val TEXTO = "Brinquito: ñandú, acción 😀\nsegunda línea"

    @JvmStatic
    fun main(args: Array<String>) {
        val espera = args.firstOrNull()?.toIntOrNull()?.coerceIn(5, 180) ?: 30
        println("== Brinquito: prueba del portapapeles ==")
        val android = PortapapelesAndroid()

        val marcaInicial =
            paso("1/4 Leo la marca de tiempo del portapapeles (no muestra avisos)") {
                android.marcaDeTiempo()
            }
        println("    marca: $marcaInicial  firma: ${android.firmas["getPrimaryClipDescription"]}")

        paso("2/4 Escribo en el portapapeles del celular") { android.escribir(TEXTO) }
        println("    firma: ${android.firmas["setPrimaryClip"]}")
        println("    Pega en una nota: debería salir \"${TEXTO.replace("\n", "⏎")}\"")
        val despuesDeEscribir = runCatching { android.marcaDeTiempo() }.getOrNull()

        println("3/4 Tienes $espera segundos: copia un texto cualquiera en el celular (por ejemplo, de la nota).")
        var cambio = false
        for (s in espera downTo 1) {
            val marca = runCatching { android.marcaDeTiempo() }.getOrNull()
            if (marca != null && marca != despuesDeEscribir) {
                cambio = true
                break
            }
            if (s % 5 == 0) println("    quedan $s s...")
            Thread.sleep(1000)
        }
        println(if (cambio) "    Vi que copiaste algo." else "    No vi un cambio de marca; leo igual.")

        val contenido = paso("4/4 Leo el portapapeles (Android 12+ puede avisar \"Shell pegó...\")") { android.leer() }
        println("    firma: ${android.firmas["getPrimaryClip"]}")
        println("    sensible: ${contenido.sensible}  largo: ${contenido.texto?.length ?: "sin texto"}")
        println("    texto: ${contenido.texto?.replace("\n", "⏎")}")
        println("Fin de la prueba.")
        exitProcess(0)
    }

    private fun <T> paso(
        titulo: String,
        accion: () -> T,
    ): T {
        println(titulo)
        val inicio = System.nanoTime()
        try {
            val resultado = accion()
            println("    OK en %.1f ms".format((System.nanoTime() - inicio) / 1e6))
            return resultado
        } catch (e: Throwable) {
            println("FALLO: ${e.javaClass.name}: ${e.message}")
            exitProcess(2)
        }
    }
}
