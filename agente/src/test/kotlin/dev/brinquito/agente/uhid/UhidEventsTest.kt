package dev.brinquito.agente.uhid

import org.assertj.core.api.Assertions.assertThat
import org.assertj.core.api.Assertions.assertThatThrownBy
import org.junit.jupiter.api.Test
import java.nio.ByteBuffer
import java.nio.ByteOrder

class UhidEventsTest {
    private fun le(bytes: ByteArray) = ByteBuffer.wrap(bytes).order(ByteOrder.LITTLE_ENDIAN)

    @Test
    fun `el evento mide lo mismo que struct uhid_event del kernel`() {
        // 4 (type) + 128 + 64 + 64 + 2 + 2 + 4 * 4 + 4096 (uhid_create2_req, el miembro más grande).
        assertThat(UhidEvents.TAMANO_EVENTO).isEqualTo(4376)
    }

    @Test
    fun `create2 pone tipo, nombre, tamaño del descriptor, bus y descriptor en su lugar`() {
        val descriptor = HidMouseDescriptor.bytes()
        val evento = UhidEvents.create2("Brinquito Mouse", descriptor, vendor = 0x1234, product = 0x5678)

        assertThat(evento).hasSize(4376)
        val b = le(evento)
        assertThat(b.getInt(0)).isEqualTo(11)
        assertThat(String(evento, 4, 15, Charsets.UTF_8)).isEqualTo("Brinquito Mouse")
        assertThat(evento[4 + 15]).isEqualTo(0.toByte())
        assertThat(b.getShort(260).toInt()).isEqualTo(descriptor.size)
        assertThat(b.getShort(262).toInt()).isEqualTo(0x06)
        assertThat(b.getInt(264)).isEqualTo(0x1234)
        assertThat(b.getInt(268)).isEqualTo(0x5678)
        assertThat(evento.copyOfRange(280, 280 + descriptor.size)).isEqualTo(descriptor)
        assertThat(evento.copyOfRange(280 + descriptor.size, evento.size)).containsOnly(0)
    }

    @Test
    fun `create2 del teclado usa el bus USB para que Android lo trate como teclado externo`() {
        val evento = UhidEvents.create2(HidKeyboardDescriptor.NOMBRE, HidKeyboardDescriptor.bytes(), bus = UhidEvents.BUS_USB)

        val b = le(evento)
        assertThat(String(evento, 4, HidKeyboardDescriptor.NOMBRE.length, Charsets.UTF_8)).isEqualTo("Brinquito Teclado")
        assertThat(b.getShort(262).toInt()).isEqualTo(0x03)
    }

    @Test
    fun `create2 rechaza un nombre que no cabe`() {
        assertThatThrownBy { UhidEvents.create2("x".repeat(128), HidMouseDescriptor.bytes()) }
            .isInstanceOf(IllegalArgumentException::class.java)
    }

    @Test
    fun `create2 rechaza un descriptor demasiado grande`() {
        assertThatThrownBy { UhidEvents.create2("m", ByteArray(4097)) }
            .isInstanceOf(IllegalArgumentException::class.java)
    }

    @Test
    fun `input2 con botón izquierdo, dx 5 y dy -3 da los bytes esperados`() {
        val evento = UhidEvents.input2(UhidEvents.reporteMouse(botones = 0b001, dx = 5, dy = -3, rueda = 0))

        val b = le(evento)
        assertThat(b.getInt(0)).isEqualTo(12)
        assertThat(b.getShort(4).toInt()).isEqualTo(4)
        assertThat(evento.copyOfRange(6, 10)).containsExactly(0x01, 0x05, 0xFD.toByte(), 0x00)
    }

    @Test
    fun `input2 rechaza un reporte demasiado grande`() {
        assertThatThrownBy { UhidEvents.input2(ByteArray(4097)) }
            .isInstanceOf(IllegalArgumentException::class.java)
    }

    @Test
    fun `el reporte del mouse acepta los límites y rechaza lo que se sale`() {
        assertThat(UhidEvents.reporteMouse(0b111, 127, -127, -127))
            .containsExactly(0x07, 0x7F, 0x81.toByte(), 0x81.toByte())
        assertThatThrownBy { UhidEvents.reporteMouse(0, 128, 0) }.isInstanceOf(IllegalArgumentException::class.java)
        assertThatThrownBy { UhidEvents.reporteMouse(0, 0, -128) }.isInstanceOf(IllegalArgumentException::class.java)
        assertThatThrownBy { UhidEvents.reporteMouse(8, 0, 0) }.isInstanceOf(IllegalArgumentException::class.java)
    }

    @Test
    fun `destroy solo lleva el tipo`() {
        val evento = UhidEvents.destroy()

        assertThat(le(evento).getInt(0)).isEqualTo(1)
        assertThat(evento.copyOfRange(4, evento.size)).containsOnly(0)
    }

    @Test
    fun `tipo lee los eventos que manda el kernel`() {
        val evento = ByteArray(UhidEvents.TAMANO_EVENTO)
        le(evento).putInt(0, UhidEvents.OPEN)

        assertThat(UhidEvents.tipo(evento)).isEqualTo(4)
    }
}
