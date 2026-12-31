package dev.brinquito.agente.servidor

import dev.brinquito.agente.Contrato
import dev.brinquito.agente.protocolo.CodigoError
import dev.brinquito.agente.protocolo.Mensaje
import dev.brinquito.agente.uhid.Particion
import dev.brinquito.agente.uhid.UhidEvents

/**
 * Lógica del agente para una conexión con la PC (design.md §5.2 y §5.3), sin sockets ni `/dev/uhid`:
 * recibe un mensaje, mueve el [mouse] y devuelve lo que hay que contestar. Se prueba en la JVM (T2.4).
 *
 * @param relojMicros hora del agente en µs, para el `ECO` (T5.3).
 * @param android versión mayor de Android, para el `LISTO`.
 */
class Sesion(
    private val mouse: MouseVirtual,
    private val relojMicros: () -> Long,
    private val android: Int = 0,
    private val ancho: Int = 0,
    private val alto: Int = 0,
) {
    private var saludada = false
    private var mouseCreado = false
    private var botones = 0

    /** `true` cuando la conexión debe cerrarse (después de `CHAU` o de un error). */
    var terminada = false
        private set

    fun recibir(mensaje: Mensaje): List<Mensaje> {
        check(!terminada) { "La sesión ya terminó." }
        if (!saludada) return saludar(mensaje)
        return when (mensaje) {
            is Mensaje.Mover -> {
                Particion.reportes(mensaje.dx, mensaje.dy, botones).forEach(mouse::reporte)
                emptyList()
            }

            is Mensaje.Botones -> {
                botones = mensaje.mascara and 0b111
                mouse.reporte(UhidEvents.reporteMouse(botones = botones, dx = 0, dy = 0))
                emptyList()
            }

            is Mensaje.Rueda -> {
                val pasos = mensaje.pasos.coerceIn(-Particion.MAXIMO, Particion.MAXIMO)
                mouse.reporte(UhidEvents.reporteMouse(botones = botones, dx = 0, dy = 0, rueda = pasos))
                emptyList()
            }

            is Mensaje.Latido -> {
                listOf(Mensaje.Eco(mensaje.marca, relojMicros()))
            }

            Mensaje.Chau -> {
                terminar()
                emptyList()
            }

            // Solo el agente manda LISTO, ERROR y ECO, y HOLA va una sola vez: cualquier otra cosa es un error.
            else -> {
                fallar(CodigoError.MENSAJE_DESCONOCIDO)
            }
        }
    }

    /** Cierra la sesión: suelta los botones y quita el mouse. Se puede llamar varias veces. */
    fun terminar() {
        terminada = true
        if (mouseCreado) {
            mouseCreado = false
            sinErrores { mouse.reporte(UhidEvents.reporteMouse(botones = 0, dx = 0, dy = 0)) }
            mouse.destruir()
        }
    }

    private fun saludar(mensaje: Mensaje): List<Mensaje> {
        if (mensaje !is Mensaje.Hola) return fallar(CodigoError.SIN_SALUDO)
        if (mensaje.version != Contrato.VERSION_PROTOCOLO) return fallar(CodigoError.VERSION_DISTINTA)
        try {
            mouse.crear()
        } catch (e: Exception) {
            System.err.println("brinquito: no pude crear el mouse virtual: ${e.message}")
            return fallar(CodigoError.SIN_MOUSE_VIRTUAL)
        }
        mouseCreado = true
        saludada = true
        return listOf(Mensaje.Listo(android.coerceIn(0, 255), ancho.coerceIn(0, 65535), alto.coerceIn(0, 65535)))
    }

    private fun fallar(codigo: Int): List<Mensaje> {
        terminar()
        return listOf(Mensaje.Error(codigo))
    }
}
