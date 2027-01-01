package dev.brinquito.agente.portapapeles

import org.assertj.core.api.Assertions.assertThat
import org.junit.jupiter.api.Test

/** Los argumentos de `IClipboard` según los tipos de cada versión de Android (design.md §12.2, T12.2). */
class ArgumentosDeIClipboardTest {
    private val texto = String::class.java
    private val entero = Int::class.javaPrimitiveType!!
    private val clip = ClipFalso::class.java

    @Test
    fun `Android 10 y 11 piden paquete y usuario`() {
        val argumentos = ArgumentosDeIClipboard.armar(listOf(texto, entero), emptyList())

        assertThat(argumentos).containsExactly("com.android.shell", 0)
    }

    @Test
    fun `Android 12 y 13 agregan la etiqueta de atribucion, que va vacia`() {
        val argumentos = ArgumentosDeIClipboard.armar(listOf(texto, texto, entero), emptyList())

        assertThat(argumentos).containsExactly("com.android.shell", null, 0)
    }

    @Test
    fun `Android 14 y 15 agregan el dispositivo virtual 0`() {
        val argumentos = ArgumentosDeIClipboard.armar(listOf(texto, texto, entero, entero), emptyList())

        assertThat(argumentos).containsExactly("com.android.shell", null, 0, 0)
    }

    @Test
    fun `setPrimaryClip pone primero el clip`() {
        val elClip = ClipFalso()

        val argumentos = ArgumentosDeIClipboard.armar(listOf(clip, texto, texto, entero, entero), listOf(elClip))

        assertThat(argumentos).containsExactly(elClip, "com.android.shell", null, 0, 0)
    }

    @Test
    fun `un parametro de un tipo desconocido no se puede armar`() {
        assertThat(ArgumentosDeIClipboard.armar(listOf(texto, java.lang.Boolean.TYPE), emptyList())).isNull()
        assertThat(ArgumentosDeIClipboard.armar(listOf(texto, Any::class.java), emptyList())).isNull()
    }

    @Test
    fun `sin lugar para los argumentos fijos no se puede armar`() {
        assertThat(ArgumentosDeIClipboard.armar(listOf(texto, entero), listOf(ClipFalso()))).isNull()
        assertThat(ArgumentosDeIClipboard.armar(emptyList(), listOf(ClipFalso()))).isNull()
    }

    @Test
    fun `un argumento fijo de otro tipo no se puede armar`() {
        assertThat(ArgumentosDeIClipboard.armar(listOf(entero, texto), listOf("no es un entero"))).isNull()
    }

    @Test
    fun `se prueban primero las firmas mas largas`() {
        val firmas = listOf(listOf(texto, entero), listOf(texto, texto, entero, entero), listOf(texto, texto, entero))

        assertThat(ArgumentosDeIClipboard.ordenar(firmas)).containsExactly(firmas[1], firmas[2], firmas[0])
    }

    private class ClipFalso
}
