package dev.brinquito.agente.portapapeles

/** Lo que hay en el portapapeles de Android. */
data class Contenido(
    /** El texto, o `null` si lo copiado no es texto (una imagen) o no hay nada. */
    val texto: String?,
    /** Android lo marcó como sensible (`android.content.extra.IS_SENSITIVE`, RF-16.2). */
    val sensible: Boolean = false,
)

/** El portapapeles de Android visto desde el agente. Lo implementa [PortapapelesAndroid]; en las pruebas, un doble. */
interface Portapapeles {
    /** Marca de tiempo del contenido actual, sin leerlo (no muestra avisos); `null` si Android no la da. */
    fun marcaDeTiempo(): Long?

    /** Lee el contenido. En Android 12+ puede mostrar "Shell pegó desde tu portapapeles". */
    fun leer(): Contenido

    /** Pone [texto] como texto sin formato. */
    fun escribir(texto: String)
}
