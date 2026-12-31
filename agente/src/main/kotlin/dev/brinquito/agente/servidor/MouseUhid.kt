package dev.brinquito.agente.servidor

import dev.brinquito.agente.uhid.HidKeyboardDescriptor
import dev.brinquito.agente.uhid.HidMouseDescriptor
import dev.brinquito.agente.uhid.UhidDevice
import dev.brinquito.agente.uhid.UhidEvents
import kotlin.concurrent.thread

/**
 * Un dispositivo HID de verdad en `/dev/uhid` (design.md §3, opción D): cada instancia abre su propio
 * `/dev/uhid`, así el mouse y el teclado se crean y se quitan por separado. Solo corre en el equipo.
 */
open class DispositivoUhid(
    private val nombre: String,
    private val descriptor: () -> ByteArray,
    private val bus: Int,
) : DispositivoVirtual {
    private var uhid: UhidDevice? = null

    @Synchronized
    override fun crear() {
        if (uhid != null) return
        val dispositivo = UhidDevice.abrir()
        uhid = dispositivo
        // El kernel manda eventos (START, OPEN, CLOSE, OUTPUT de las luces...): hay que leerlos para que su cola
        // no se llene.
        thread(isDaemon = true, name = "lector-uhid") {
            val buffer = ByteArray(UhidEvents.TAMANO_EVENTO)
            while (runCatching { dispositivo.leer(buffer) }.getOrDefault(-1) > 0) {
                // se descartan
            }
        }
        dispositivo.escribir(UhidEvents.create2(nombre, descriptor(), bus = bus))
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

/** "Brinquito Mouse": el puntero nativo de Android (hito 1). */
class MouseUhid :
    DispositivoUhid("Brinquito Mouse", HidMouseDescriptor::bytes, UhidEvents.BUS_VIRTUAL),
    MouseVirtual

/**
 * "Brinquito Teclado" (hito 2, ADR 0011). Va en el bus USB: Android solo deja elegir la distribución de los
 * teclados que considera externos, y para el kernel de Android un teclado en el bus virtual es interno.
 */
class TecladoUhid :
    DispositivoUhid(HidKeyboardDescriptor.NOMBRE, HidKeyboardDescriptor::bytes, UhidEvents.BUS_USB),
    TecladoVirtual
