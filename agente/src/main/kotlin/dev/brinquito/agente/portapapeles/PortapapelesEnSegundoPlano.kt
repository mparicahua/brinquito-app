package dev.brinquito.agente.portapapeles

import dev.brinquito.agente.protocolo.EstadoPortapapeles
import dev.brinquito.agente.protocolo.Mensaje
import java.util.concurrent.ExecutorService
import java.util.concurrent.Executors
import java.util.concurrent.Future
import java.util.concurrent.RejectedExecutionException
import java.util.concurrent.TimeUnit
import java.util.concurrent.TimeoutException

/**
 * Hace el trabajo de [SincroDelAgente] en un hilo propio, para que un texto grande no frene el mouse: escribir en el
 * portapapeles de Android puede tardar, y mientras tanto los `MOVER` que llegan detrás siguen moviendo el puntero
 * (design.md §12.2). Todo el portapapeles pasa por ese único hilo, así que escribir y pedir nunca se mezclan.
 *
 * Las teclas sí esperan a que termine la escritura ([esperar]), para que un `Ctrl+V` justo al saltar pegue lo nuevo
 * (RF-14.1).
 */
class PortapapelesEnSegundoPlano(
    private val sincro: SincroDelAgente,
) {
    private val hilo: ExecutorService =
        Executors.newSingleThreadExecutor { tarea -> Thread(tarea, "brinquito-portapapeles").apply { isDaemon = true } }

    @Volatile
    private var pendiente: Future<*>? = null

    /** Pone [texto] en el portapapeles del celular sin esperar a que Android termine. */
    fun escribir(texto: String) {
        pendiente = runCatching { hilo.submit { sincro.recibirDeLaPc(texto) } }.getOrNull()
    }

    /** Espera a que termine la última escritura, hasta [maximoMs]. `false` si se rindió antes. */
    fun esperar(maximoMs: Long): Boolean {
        val tarea = pendiente ?: return true
        return try {
            tarea.get(maximoMs, TimeUnit.MILLISECONDS)
            true
        } catch (_: TimeoutException) {
            false
        } catch (_: Exception) {
            true
        }
    }

    /** Lo que hay que contestarle a `PEDIR_PORTAPAPELES`, después de cualquier escritura pendiente. */
    fun pedir(): Mensaje.Portapapeles =
        try {
            hilo.submit<Mensaje.Portapapeles> { sincro.pedir() }.get()
        } catch (_: RejectedExecutionException) {
            Mensaje.Portapapeles(EstadoPortapapeles.NO_SE_PUDO, "")
        }

    /** Detiene el hilo al cerrar la sesión. */
    fun cerrar() {
        hilo.shutdownNow()
    }
}
