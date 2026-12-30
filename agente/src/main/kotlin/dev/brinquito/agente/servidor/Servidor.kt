package dev.brinquito.agente.servidor

import dev.brinquito.agente.protocolo.CodigoError
import dev.brinquito.agente.protocolo.EscritorProtocolo
import dev.brinquito.agente.protocolo.LectorProtocolo
import dev.brinquito.agente.protocolo.Mensaje
import dev.brinquito.agente.protocolo.ProtocoloException
import java.io.InputStream
import java.io.OutputStream

/**
 * Bucle de una conexión: lee bytes de la PC, los pasa por la [sesion] y escribe las respuestas (design.md §5.3).
 * Termina cuando la PC cierra el socket, manda `CHAU` o algo no sigue el protocolo; siempre quita el mouse.
 */
object Servidor {
    fun atender(
        entrada: InputStream,
        salida: OutputStream,
        sesion: Sesion,
    ) {
        val lector = LectorProtocolo()
        val buffer = ByteArray(4096)
        try {
            while (!sesion.terminada) {
                val leidos = entrada.read(buffer)
                if (leidos <= 0) break
                lector.agregar(buffer, 0, leidos)
                while (!sesion.terminada) {
                    val mensaje = lector.siguiente() ?: break
                    val respuestas = sesion.recibir(mensaje)
                    if (respuestas.isNotEmpty()) {
                        respuestas.forEach { salida.write(EscritorProtocolo.escribir(it)) }
                        salida.flush()
                    }
                }
            }
        } catch (e: ProtocoloException) {
            System.err.println("brinquito: ${e.message}")
            sinErrores {
                salida.write(EscritorProtocolo.escribir(Mensaje.Error(CodigoError.MENSAJE_DESCONOCIDO)))
                salida.flush()
            }
        } finally {
            sesion.terminar()
        }
    }
}
