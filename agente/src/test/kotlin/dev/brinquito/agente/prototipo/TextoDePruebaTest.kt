package dev.brinquito.agente.prototipo

import org.assertj.core.api.Assertions.assertThat
import org.junit.jupiter.api.Test

class TextoDePruebaTest {
    @Test
    fun `cada pulsacion baja la tecla, la suelta y despues suelta los modificadores`() {
        val reportes = TextoDePrueba.reportes()

        assertThat(reportes).hasSize(TextoDePrueba.pulsaciones.size * 3)
        assertThat(reportes.take(3)).containsExactly(
            0x02 to listOf(0x0B),
            0x02 to emptyList(),
            0 to emptyList(),
        )
        assertThat(reportes.last()).isEqualTo(0 to emptyList<Int>())
    }

    @Test
    fun `la arroba usa AltGr`() {
        assertThat(TextoDePrueba.pulsaciones).contains(TextoDePrueba.Pulsacion(0x40, 0x14))
    }
}
