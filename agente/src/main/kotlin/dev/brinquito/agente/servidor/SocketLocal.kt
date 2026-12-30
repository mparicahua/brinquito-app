package dev.brinquito.agente.servidor

import java.io.Closeable
import java.io.InputStream
import java.io.OutputStream

/**
 * Socket local abstracto de Android (`LocalServerSocket`, ADR 0005), usado por reflexión para no compilar contra
 * `android.jar` (ADR 0009). Solo llega a él quien pasa por ADB: no abre puertos de red (RNF-7).
 */
class SocketLocal private constructor(
    private val servidor: Any,
) : Closeable {
    /** Espera a la PC y devuelve la conexión. */
    fun aceptar(): Conexion {
        val socket = servidor.javaClass.getMethod("accept").invoke(servidor)
        val clase = socket.javaClass
        return Conexion(
            entrada = clase.getMethod("getInputStream").invoke(socket) as InputStream,
            salida = clase.getMethod("getOutputStream").invoke(socket) as OutputStream,
            cerrar = { clase.getMethod("close").invoke(socket) },
        )
    }

    override fun close() {
        sinErrores { servidor.javaClass.getMethod("close").invoke(servidor) }
    }

    /** Una conexión con la PC. */
    class Conexion(
        val entrada: InputStream,
        val salida: OutputStream,
        private val cerrar: () -> Unit,
    ) : Closeable {
        override fun close() {
            sinErrores { cerrar() }
        }
    }

    companion object {
        fun escuchar(nombre: String): SocketLocal {
            val clase = Class.forName("android.net.LocalServerSocket")
            return SocketLocal(clase.getConstructor(String::class.java).newInstance(nombre))
        }
    }
}
