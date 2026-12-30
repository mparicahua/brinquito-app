package dev.brinquito.agente.prototipo

import org.assertj.core.api.Assertions.assertThat
import org.assertj.core.api.Assertions.assertThatThrownBy
import org.junit.jupiter.api.Test

class CirculoTest {
    @Test
    fun `cada vuelta termina donde empezó`() {
        val pasos = Circulo.pasos(radio = 250, pasosPorVuelta = 120, vueltas = 3)

        assertThat(pasos).hasSize(360)
        pasos.chunked(120).forEach { vuelta ->
            assertThat(vuelta.sumOf { it.dx }).isZero()
            assertThat(vuelta.sumOf { it.dy }).isZero()
        }
    }

    @Test
    fun `ningún paso se sale del rango de un reporte HID`() {
        val pasos = Circulo.pasos(radio = 2000, pasosPorVuelta = 120, vueltas = 1)

        assertThat(pasos).allSatisfy { assertThat(it.dx).isBetween(-127, 127) }
        assertThat(pasos).allSatisfy { assertThat(it.dy).isBetween(-127, 127) }
    }

    @Test
    fun `rechaza parámetros inválidos`() {
        assertThatThrownBy { Circulo.pasos(0, 120, 1) }.isInstanceOf(IllegalArgumentException::class.java)
    }
}
