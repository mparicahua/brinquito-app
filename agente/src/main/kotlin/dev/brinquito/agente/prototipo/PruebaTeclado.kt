package dev.brinquito.agente.prototipo

import dev.brinquito.agente.uhid.HidKeyboardDescriptor
import dev.brinquito.agente.uhid.UhidDevice
import dev.brinquito.agente.uhid.UhidEvents
import kotlin.concurrent.thread
import kotlin.system.exitProcess

/**
 * Prueba rápida del teclado virtual (tarea T7.1, riesgo primero del hito 2): crea "Brinquito Teclado" por UHID,
 * espera a que se abra una nota, escribe [TextoDePrueba.ESPERADO] y quita el teclado. Guía en
 * docs/prototipo-uhid.md §7.
 *
 * Uso: `app_process / dev.brinquito.agente.prototipo.PruebaTeclado [segundos de espera]` (por defecto 20).
 */
object PruebaTeclado {
    private const val PAUSA_MS = 60L

    @JvmStatic
    fun main(args: Array<String>) {
        val espera = args.firstOrNull()?.toIntOrNull()?.coerceIn(3, 120) ?: 20
        println("== Brinquito: prueba del teclado virtual UHID ==")

        val uhid =
            try {
                UhidDevice.abrir()
            } catch (e: Exception) {
                println("FALLO: ${e.message}")
                exitProcess(2)
            }
        thread(isDaemon = true, name = "lector-uhid") { leerEventosDelKernel(uhid) }
        Runtime.getRuntime().addShutdownHook(
            thread(start = false) {
                try {
                    uhid.escribir(UhidEvents.destroy())
                } catch (_: Exception) {
                    // ya estaba cerrado
                }
            },
        )

        uhid.escribir(UhidEvents.create2(HidKeyboardDescriptor.NOMBRE, HidKeyboardDescriptor.bytes(), bus = UhidEvents.BUS_USB))
        println("1/4 Creé el teclado virtual \"${HidKeyboardDescriptor.NOMBRE}\".")
        println("2/4 Tienes $espera segundos: abre una nota (o un chat) y toca donde se escribe.")
        for (s in espera downTo 1) {
            if (s % 5 == 0 || s <= 3) println("    escribo en $s...")
            Thread.sleep(1000)
        }

        println("3/4 Escribiendo. Con \"Español (Latinoamérica)\" debería salir: ${TextoDePrueba.ESPERADO}")
        TextoDePrueba.reportes().forEach { (modificadores, teclas) ->
            uhid.escribir(UhidEvents.input2(HidKeyboardDescriptor.reporte(modificadores, teclas)))
            Thread.sleep(PAUSA_MS)
        }
        Thread.sleep(1500)

        uhid.escribir(UhidEvents.destroy())
        uhid.close()
        println("4/4 Quité el teclado virtual. Fin de la prueba.")
        exitProcess(0)
    }

    private fun leerEventosDelKernel(uhid: UhidDevice) {
        val buffer = ByteArray(UhidEvents.TAMANO_EVENTO)
        while (true) {
            val leidos = runCatching { uhid.leer(buffer) }.getOrDefault(-1)
            if (leidos <= 0) return
            val mensaje =
                when (UhidEvents.tipo(buffer)) {
                    UhidEvents.START -> "el kernel registró el teclado (UHID_START)"
                    UhidEvents.OPEN -> "Android abrió el teclado (UHID_OPEN): buena señal"
                    UhidEvents.CLOSE -> "Android cerró el teclado (UHID_CLOSE)"
                    UhidEvents.OUTPUT -> "Android cambió las luces del teclado (UHID_OUTPUT)"
                    else -> null
                }
            if (mensaje != null) println("    [kernel] $mensaje")
        }
    }
}
