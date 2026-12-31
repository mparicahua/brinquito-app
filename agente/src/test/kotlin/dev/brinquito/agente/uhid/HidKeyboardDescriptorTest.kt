package dev.brinquito.agente.uhid

import org.assertj.core.api.Assertions.assertThat
import org.assertj.core.api.Assertions.assertThatThrownBy
import org.junit.jupiter.api.Test

/** Teclado de arranque de design.md §11.2 (T8.2). */
class HidKeyboardDescriptorTest {
    private val descriptor = HidKeyboardDescriptor.bytes().map { it.toInt() and 0xFF }

    @Test
    fun `declara un teclado de escritorio generico`() {
        assertThat(descriptor.take(4)).containsExactly(0x05, 0x01, 0x09, 0x06)
    }

    @Test
    fun `abre y cierra sus colecciones`() {
        assertThat(descriptor.count { it == 0xA1 }).isEqualTo(descriptor.count { it == 0xC0 })
        assertThat(descriptor.last()).isEqualTo(0xC0)
    }

    @Test
    fun `el reporte de entrada mide 8 bytes y el de salida de las luces 1 byte`() {
        val (entrada, salida) = bitsPorTipo()

        assertThat(entrada).isEqualTo(HidKeyboardDescriptor.TAMANO_REPORTE * 8)
        assertThat(salida).isEqualTo(8)
    }

    @Test
    fun `las teclas llegan hasta el codigo 0xE7`() {
        // Logical Maximum de 2 bytes (0x26 E7 00): con 1 byte, 0xE7 se leería como un número negativo.
        assertThat(descriptor.windowed(3).any { it == listOf(0x26, 0xE7, 0x00) }).isTrue()
        assertThat(descriptor.windowed(2).any { it == listOf(0x29, 0xE7) }).isTrue()
    }

    @Test
    fun `reporte con modificadores y teclas`() {
        val reporte = HidKeyboardDescriptor.reporte(0b0000_0010, listOf(0x04, 0x33))

        assertThat(reporte.map { it.toInt() and 0xFF }).containsExactly(0x02, 0, 0x04, 0x33, 0, 0, 0, 0)
    }

    @Test
    fun `reporte vacio`() {
        assertThat(HidKeyboardDescriptor.reporte(0, emptyList()).toList()).containsOnly(0.toByte())
    }

    @Test
    fun `reporte con mas de 6 teclas no se puede armar`() {
        assertThatThrownBy { HidKeyboardDescriptor.reporte(0, List(7) { 4 + it }) }
            .isInstanceOf(IllegalArgumentException::class.java)
    }

    private fun bitsPorTipo(): Pair<Int, Int> {
        var tamano = 0
        var cuenta = 0
        var entrada = 0
        var salida = 0
        var i = 0
        while (i < descriptor.size) {
            val prefijo = descriptor[i]
            val largo = listOf(0, 1, 2, 4)[prefijo and 0x03]
            val valor = if (largo > 0) descriptor[i + 1] else 0
            when (prefijo and 0xFC) {
                0x74 -> tamano = valor
                0x94 -> cuenta = valor
                0x80 -> entrada += tamano * cuenta
                0x90 -> salida += tamano * cuenta
            }
            i += 1 + largo
        }
        return entrada to salida
    }
}
