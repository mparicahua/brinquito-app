package dev.brinquito.agente.uhid

import org.assertj.core.api.Assertions.assertThat
import org.junit.jupiter.api.Test
import org.junit.jupiter.params.ParameterizedTest
import org.junit.jupiter.params.provider.CsvSource

/** T2.2: un MOVER grande se parte en reportes de ±127 sin perder movimiento (RF-4.2). */
class ParticionTest {
    @Test
    fun `mover 300 y -10 da reportes de 127 como maximo que suman exactamente lo pedido`() {
        val reportes = Particion.reportes(300, -10, botones = 0)

        assertThat(reportes).allSatisfy { r ->
            assertThat(r[1].toInt()).isBetween(-127, 127)
            assertThat(r[2].toInt()).isBetween(-127, 127)
        }
        assertThat(reportes.sumOf { it[1].toInt() }).isEqualTo(300)
        assertThat(reportes.sumOf { it[2].toInt() }).isEqualTo(-10)
        assertThat(reportes).hasSize(3)
    }

    @Test
    fun `los botones se mantienen en todos los reportes`() {
        val reportes = Particion.reportes(-400, 400, botones = 0b001)

        assertThat(reportes).allSatisfy { assertThat(it[0].toInt()).isEqualTo(1) }
    }

    @Test
    fun `un movimiento pequeno es un solo reporte con la rueda en cero`() {
        val reportes = Particion.reportes(5, -3, botones = 0b010)

        assertThat(reportes).hasSize(1)
        assertThat(reportes[0]).isEqualTo(byteArrayOf(2, 5, -3, 0))
    }

    @ParameterizedTest
    @CsvSource("32767,-32768", "-32768,32767", "127,-127", "128,0", "0,0")
    fun `cualquier movimiento de 16 bits suma exacto`(
        dx: Int,
        dy: Int,
    ) {
        val reportes = Particion.reportes(dx, dy, botones = 0)

        assertThat(reportes.sumOf { it[1].toInt() }).isEqualTo(dx)
        assertThat(reportes.sumOf { it[2].toInt() }).isEqualTo(dy)
    }
}
