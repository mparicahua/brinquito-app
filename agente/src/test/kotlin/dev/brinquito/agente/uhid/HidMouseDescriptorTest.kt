package dev.brinquito.agente.uhid

import org.assertj.core.api.Assertions.assertThat
import org.junit.jupiter.api.Test

class HidMouseDescriptorTest {
    private val descriptor = HidMouseDescriptor.bytes().map { it.toInt() and 0xFF }

    @Test
    fun `declara un mouse de escritorio genérico`() {
        assertThat(descriptor.take(4)).containsExactly(0x05, 0x01, 0x09, 0x02)
    }

    @Test
    fun `abre y cierra sus colecciones`() {
        assertThat(descriptor.count { it == 0xA1 }).isEqualTo(descriptor.count { it == 0xC0 })
        assertThat(descriptor.last()).isEqualTo(0xC0)
    }

    @Test
    fun `cada reporte mide 4 bytes`() {
        // Suma Report Size × Report Count de cada Input, recorriendo los elementos cortos del descriptor.
        var tamano = 0
        var cuenta = 0
        var bits = 0
        var i = 0
        while (i < descriptor.size) {
            val prefijo = descriptor[i]
            val largo = listOf(0, 1, 2, 4)[prefijo and 0x03]
            val valor = if (largo > 0) descriptor[i + 1] else 0
            when (prefijo and 0xFC) {
                0x74 -> tamano = valor

                // Report Size
                0x94 -> cuenta = valor

                // Report Count
                0x80 -> bits += tamano * cuenta // Input
            }
            i += 1 + largo
        }
        assertThat(bits).isEqualTo(HidMouseDescriptor.TAMANO_REPORTE * 8)
    }

    @Test
    fun `cada llamada devuelve una copia`() {
        val a = HidMouseDescriptor.bytes()
        a[0] = 0
        assertThat(HidMouseDescriptor.bytes()[0]).isEqualTo(0x05.toByte())
    }
}
