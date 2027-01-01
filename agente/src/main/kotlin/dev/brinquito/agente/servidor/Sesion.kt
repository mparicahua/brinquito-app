package dev.brinquito.agente.servidor

import dev.brinquito.agente.Contrato
import dev.brinquito.agente.portapapeles.PortapapelesEnSegundoPlano
import dev.brinquito.agente.protocolo.CodigoError
import dev.brinquito.agente.protocolo.EstadoPortapapeles
import dev.brinquito.agente.protocolo.Mensaje
import dev.brinquito.agente.uhid.HidKeyboardDescriptor
import dev.brinquito.agente.uhid.Particion
import dev.brinquito.agente.uhid.UhidEvents

/**
 * Lógica del agente para una conexión con la PC (design.md §5.2 y §5.3), sin sockets ni `/dev/uhid`:
 * recibe un mensaje, mueve el [mouse] y devuelve lo que hay que contestar. Se prueba en la JVM (T2.4).
 *
 * @param relojMicros hora del agente en µs, para el `ECO` (T5.3).
 * @param android versión mayor de Android, para el `LISTO`.
 * @param teclado "Brinquito Teclado" del hito 2; se crea con `TECLADO(1)` y se quita con `TECLADO(0)` (RF-13).
 *   Sin teclado, esos mensajes se ignoran.
 * @param portapapeles portapapeles del celular del hito 3 (design.md §12). Sin él, `PEDIR_PORTAPAPELES` se contesta
 *   "no se pudo".
 */
class Sesion(
    private val mouse: MouseVirtual,
    private val relojMicros: () -> Long,
    private val android: Int = 0,
    private val ancho: Int = 0,
    private val alto: Int = 0,
    private val teclado: TecladoVirtual? = null,
    private val portapapeles: PortapapelesEnSegundoPlano? = null,
    private val esperaDelPortapapelesMs: Long = ESPERA_DEL_PORTAPAPELES_MS,
) {
    private var saludada = false
    private var mouseCreado = false
    private var botones = 0
    private var tecladoCreado = false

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

            is Mensaje.Teclas -> {
                // Un Ctrl+V justo al saltar tiene que pegar lo nuevo: la tecla espera a que el texto esté puesto (RF-14.1).
                portapapeles?.esperar(esperaDelPortapapelesMs)
                if (tecladoCreado) {
                    teclado?.reporte(HidKeyboardDescriptor.reporte(mensaje.modificadores and 0xFF, mensaje.teclas.take(6)))
                }
                emptyList()
            }

            is Mensaje.Teclado -> {
                if (mensaje.crear) crearTeclado() else quitarTeclado()
                emptyList()
            }

            // Se escribe en otro hilo para no frenar el mouse; las teclas esperan a que termine (ver TECLAS).
            is Mensaje.Portapapeles -> {
                if (mensaje.estado == EstadoPortapapeles.TEXTO) portapapeles?.escribir(mensaje.texto)
                emptyList()
            }

            Mensaje.PedirPortapapeles -> {
                listOf(portapapeles?.pedir() ?: Mensaje.Portapapeles(EstadoPortapapeles.NO_SE_PUDO, ""))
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

    /** Cierra la sesión: suelta los botones y las teclas, y quita el mouse y el teclado. Se puede llamar varias veces. */
    fun terminar() {
        terminada = true
        portapapeles?.cerrar()
        quitarTeclado()
        if (mouseCreado) {
            mouseCreado = false
            sinErrores { mouse.reporte(UhidEvents.reporteMouse(botones = 0, dx = 0, dy = 0)) }
            mouse.destruir()
        }
    }

    private fun crearTeclado() {
        val teclado = teclado ?: return
        if (tecladoCreado) return
        try {
            teclado.crear()
            tecladoCreado = true
        } catch (e: Exception) {
            // Sin teclado, el mouse sigue funcionando: no se corta la conexión.
            System.err.println("brinquito: no pude crear el teclado virtual: ${e.message}")
        }
    }

    private fun quitarTeclado() {
        val teclado = teclado ?: return
        if (!tecladoCreado) return
        tecladoCreado = false
        sinErrores { teclado.reporte(HidKeyboardDescriptor.reporte(0, emptyList())) }
        teclado.destruir()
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

    companion object {
        /** Cuánto espera una tecla a que termine de escribirse el portapapeles (RF-14.1). */
        const val ESPERA_DEL_PORTAPAPELES_MS = 500L
    }
}
