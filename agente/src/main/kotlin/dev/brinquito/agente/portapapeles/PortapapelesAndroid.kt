package dev.brinquito.agente.portapapeles

import java.lang.reflect.InvocationTargetException
import java.lang.reflect.Method

/**
 * El portapapeles de Android por el servicio del sistema `clipboard` (`IClipboard`), por reflexión para no compilar
 * contra `android.jar` (ADR 0009, design.md §12.2). Llama como el paquete `com.android.shell`, que es el del
 * usuario con el que corre el agente. Solo funciona en el equipo; se prueba con `PruebaPortapapeles`.
 */
class PortapapelesAndroid : Portapapeles {
    private val servicio: Any by lazy {
        val binder =
            Class
                .forName("android.os.ServiceManager")
                .getMethod("getService", String::class.java)
                .invoke(null, "clipboard") ?: error("Android no tiene el servicio clipboard")
        Class
            .forName("android.content.IClipboard\$Stub")
            .getMethod("asInterface", Class.forName("android.os.IBinder"))
            .invoke(null, binder) ?: error("No pude abrir IClipboard")
    }

    /** Qué firma de cada método se usó la última vez (para la prueba rápida). */
    val firmas = mutableMapOf<String, String>()

    override fun marcaDeTiempo(): Long? {
        val descripcion = llamar("getPrimaryClipDescription") ?: return 0L
        return runCatching { descripcion.javaClass.getMethod("getTimestamp").invoke(descripcion) as Long }.getOrNull()
    }

    override fun leer(): Contenido {
        val clip = llamar("getPrimaryClip") ?: return Contenido(null)
        val clase = clip.javaClass
        val sensible =
            runCatching {
                val descripcion = clase.getMethod("getDescription").invoke(clip)
                val extras = descripcion?.javaClass?.getMethod("getExtras")?.invoke(descripcion)
                extras?.javaClass?.getMethod("getBoolean", String::class.java)?.invoke(extras, EXTRA_SENSIBLE) as Boolean? ?: false
            }.getOrDefault(false)
        val cantidad = clase.getMethod("getItemCount").invoke(clip) as Int
        if (cantidad == 0) return Contenido(null, sensible)
        val item = clase.getMethod("getItemAt", Int::class.javaPrimitiveType).invoke(clip, 0)
        val texto = item?.javaClass?.getMethod("getText")?.invoke(item) as CharSequence?
        return Contenido(texto?.toString(), sensible)
    }

    override fun escribir(texto: String) {
        val clip =
            Class
                .forName("android.content.ClipData")
                .getMethod("newPlainText", CharSequence::class.java, CharSequence::class.java)
                .invoke(null, ETIQUETA, texto)
        llamar("setPrimaryClip", clip)
    }

    private fun llamar(
        nombre: String,
        vararg fijos: Any?,
    ): Any? {
        val metodos: List<Method> = servicio.javaClass.methods.filter { it.name == nombre }
        val porFirma = metodos.associateBy { it.parameterTypes.toList() }
        for (firma in ArgumentosDeIClipboard.ordenar(porFirma.keys.toList())) {
            val argumentos = ArgumentosDeIClipboard.armar(firma, fijos.toList()) ?: continue
            firmas[nombre] = firma.joinToString(prefix = "(", postfix = ")") { it.simpleName }
            try {
                return porFirma.getValue(firma).invoke(servicio, *argumentos)
            } catch (e: InvocationTargetException) {
                throw e.targetException
            }
        }
        error("IClipboard.$nombre no tiene una forma conocida: ${metodos.map { it.parameterTypes.toList() }}")
    }

    companion object {
        /** Etiqueta del texto que pone Brinquito (Android la muestra en algunos avisos). */
        const val ETIQUETA = "Brinquito"

        /** Marca de Android 13+ para textos sensibles (RF-16.2). */
        const val EXTRA_SENSIBLE = "android.content.extra.IS_SENSITIVE"
    }
}
