package dev.brinquito.agente.uhid

import java.io.Closeable
import java.io.FileDescriptor
import java.io.FileInputStream
import java.io.FileOutputStream
import java.io.RandomAccessFile
import java.lang.reflect.InvocationTargetException

/**
 * Acceso a `/dev/uhid`. Cada [escribir] es una sola llamada `write()` con un evento completo, como pide el kernel.
 *
 * Se abre con `android.system.Os.open(O_RDWR)` por reflexión, para no compilar contra `android.jar`
 * (ADR 0009). Si eso falla, se intenta con [RandomAccessFile]. Solo funciona en el dispositivo.
 */
class UhidDevice private constructor(
    private val fd: FileDescriptor,
    private val cerrar: () -> Unit,
    /** Cómo se abrió, para el diagnóstico. */
    val via: String,
) : Closeable {
    private val salida = FileOutputStream(fd)
    private val entrada = FileInputStream(fd)

    fun escribir(evento: ByteArray) {
        salida.write(evento)
    }

    /** Bloquea hasta que el kernel mande un evento (START, OPEN, CLOSE…). Devuelve −1 si se cerró. */
    fun leer(buffer: ByteArray): Int = entrada.read(buffer)

    override fun close() = cerrar()

    companion object {
        const val RUTA = "/dev/uhid"

        fun abrir(ruta: String = RUTA): UhidDevice {
            val errores = mutableListOf<String>()
            try {
                val os = Class.forName("android.system.Os")
                val oRdwr = Class.forName("android.system.OsConstants").getField("O_RDWR").getInt(null)
                val abrir = os.getMethod("open", String::class.java, Int::class.javaPrimitiveType, Int::class.javaPrimitiveType)
                val fd = abrir.invoke(null, ruta, oRdwr, 0) as FileDescriptor
                val cerrar = os.getMethod("close", FileDescriptor::class.java)
                return UhidDevice(fd, { cerrar.invoke(null, fd) }, "android.system.Os")
            } catch (e: InvocationTargetException) {
                errores += "Os.open: ${e.targetException}"
            } catch (e: ReflectiveOperationException) {
                errores += "Os.open no disponible: $e"
            }
            try {
                val archivo = RandomAccessFile(ruta, "rw")
                return UhidDevice(archivo.fd, archivo::close, "RandomAccessFile")
            } catch (e: Exception) {
                errores += "RandomAccessFile: $e"
            }
            throw IllegalStateException("No pude abrir $ruta. " + errores.joinToString(" | "))
        }
    }
}
