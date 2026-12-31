package dev.brinquito.agente.servidor

import dev.brinquito.agente.uhid.HidMouseDescriptor
import dev.brinquito.agente.uhid.UhidDevice
import dev.brinquito.agente.uhid.UhidEvents
import kotlin.concurrent.thread

/**
 * [MouseVirtual] de verdad: el mouse HID "Brinquito Mouse" en `/dev/uhid` (design.md §3, opción D).
 * Solo corre en el equipo; se prueba con docs/probar-agente.md.
 */
class MouseUhid : MouseVirtual {
    private var uhid: UhidDevice? = null

    override fun crear() {
        val dispositivo = UhidDevice.abrir()
        uhid = dispositivo
        // El kernel manda eventos (START, OPEN, CLOSE...): hay que leerlos para que su cola no se llene.
        thread(isDaemon = true, name = "lector-uhid") {
            val buffer = ByteArray(UhidEvents.TAMANO_EVENTO)
            while (runCatching { dispositivo.leer(buffer) }.getOrDefault(-1) > 0) {
                // se descartan
            }
        }
        dispositivo.escribir(UhidEvents.create2("Brinquito Mouse", HidMouseDescriptor.bytes()))
    }

    override fun reporte(bytes: ByteArray) {
        uhid?.escribir(UhidEvents.input2(bytes))
    }

    @Synchronized
    override fun destruir() {
        val dispositivo = uhid ?: return
        uhid = null
        sinErrores { dispositivo.escribir(UhidEvents.destroy()) }
        sinErrores { dispositivo.close() }
    }
}
