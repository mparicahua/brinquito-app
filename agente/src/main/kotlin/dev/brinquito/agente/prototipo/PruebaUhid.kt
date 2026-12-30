package dev.brinquito.agente.prototipo

import dev.brinquito.agente.uhid.HidMouseDescriptor
import dev.brinquito.agente.uhid.UhidDevice
import dev.brinquito.agente.uhid.UhidEvents
import kotlin.concurrent.thread
import kotlin.system.exitProcess

/**
 * Prueba rápida de factibilidad (tarea T0.7, ADR 0008): crea un mouse virtual por UHID, hace aparecer el puntero
 * nativo de Android, dibuja círculos y lo quita. No necesita la app de Windows. Instrucciones en
 * docs/prototipo-uhid.md.
 *
 * Uso: `app_process / dev.brinquito.agente.prototipo.PruebaUhid [vueltas]` (por defecto 3).
 */
object PruebaUhid {
    private const val RADIO = 250
    private const val PASOS_POR_VUELTA = 120
    private const val PAUSA_MS = 16L // unos 60 movimientos por segundo

    @JvmStatic
    fun main(args: Array<String>) {
        val vueltas = args.firstOrNull()?.toIntOrNull()?.coerceIn(1, 20) ?: 3
        println("== Brinquito: prueba del mouse virtual UHID ==")

        val uhid =
            try {
                UhidDevice.abrir()
            } catch (e: Exception) {
                println("FALLO: ${e.message}")
                println("Copia este mensaje y mándalo. Si el celular es Xiaomi/POCO, revisa docs/prototipo-uhid.md §5.")
                exitProcess(2)
            }
        println("1/5 Abrí ${UhidDevice.RUTA} (vía ${uhid.via}).")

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

        uhid.escribir(UhidEvents.create2("Brinquito Mouse", HidMouseDescriptor.bytes()))
        println("2/5 Creé el mouse virtual \"Brinquito Mouse\".")
        Thread.sleep(1000)

        // Android esconde el puntero de un mouse quieto: un ida y vuelta de 1 conteo lo hace aparecer (design.md §5.3).
        mover(uhid, 1, 0)
        mover(uhid, -1, 0)
        println("3/5 Ahora debería verse el puntero de mouse en la pantalla.")
        Thread.sleep(1500)

        println("4/5 Dibujando $vueltas círculos...")
        val tiempos = LongArray(PASOS_POR_VUELTA * vueltas)
        Circulo.pasos(RADIO, PASOS_POR_VUELTA, vueltas).forEachIndexed { i, paso ->
            tiempos[i] = mover(uhid, paso.dx, paso.dy)
            Thread.sleep(PAUSA_MS)
        }
        tiempos.sort()
        println(
            "    Tiempo por escritura en UHID: mediana ${micros(tiempos[tiempos.size / 2])}, " +
                "p95 ${micros(tiempos[tiempos.size * 95 / 100])}, máximo ${micros(tiempos.last())}.",
        )
        Thread.sleep(1000)

        uhid.escribir(UhidEvents.destroy())
        uhid.close()
        println("5/5 Quité el mouse virtual: el puntero debería desaparecer. Fin de la prueba.")
        exitProcess(0)
    }

    /** Mueve el puntero y devuelve cuánto tardó la escritura, en nanosegundos. */
    private fun mover(
        uhid: UhidDevice,
        dx: Int,
        dy: Int,
    ): Long {
        val inicio = System.nanoTime()
        uhid.escribir(UhidEvents.input2(UhidEvents.reporteMouse(botones = 0, dx = dx, dy = dy)))
        return System.nanoTime() - inicio
    }

    private fun leerEventosDelKernel(uhid: UhidDevice) {
        val buffer = ByteArray(UhidEvents.TAMANO_EVENTO)
        while (true) {
            val leidos = runCatching { uhid.leer(buffer) }.getOrDefault(-1)
            if (leidos <= 0) return
            val mensaje =
                when (UhidEvents.tipo(buffer)) {
                    UhidEvents.START -> "el kernel registró el mouse (UHID_START)"
                    UhidEvents.OPEN -> "Android abrió el mouse (UHID_OPEN): buena señal"
                    UhidEvents.CLOSE -> "Android cerró el mouse (UHID_CLOSE)"
                    UhidEvents.STOP -> "el kernel quitó el mouse (UHID_STOP)"
                    else -> null
                }
            if (mensaje != null) println("    [kernel] $mensaje")
        }
    }

    private fun micros(nanos: Long) = "%.0f µs".format(nanos / 1000.0)
}
