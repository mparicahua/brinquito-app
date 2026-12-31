package dev.brinquito.agente.servidor

import dev.brinquito.agente.Contrato
import dev.brinquito.agente.protocolo.CodigoError
import dev.brinquito.agente.protocolo.Mensaje
import org.assertj.core.api.Assertions.assertThat
import org.assertj.core.api.Assertions.assertThatThrownBy
import org.junit.jupiter.api.Test

/** Lógica del agente para una conexión (T2.4, design.md §5.3). */
class SesionTest {
    private val mouse = MouseFalso()
    private val sesion = Sesion(mouse, relojMicros = { 777L }, android = 15, ancho = 1220, alto = 2712)

    private fun saludada(): Sesion = sesion.also { it.recibir(Mensaje.Hola(Contrato.VERSION_PROTOCOLO)) }

    @Test
    fun `hola con la version correcta crea el mouse y contesta listo`() {
        val respuesta = sesion.recibir(Mensaje.Hola(Contrato.VERSION_PROTOCOLO))

        assertThat(respuesta).containsExactly(Mensaje.Listo(15, 1220, 2712))
        assertThat(mouse.eventos).containsExactly("crear")
        assertThat(sesion.terminada).isFalse()
    }

    @Test
    fun `hola con otra version contesta error y termina sin crear el mouse`() {
        val respuesta = sesion.recibir(Mensaje.Hola(99))

        assertThat(respuesta).containsExactly(Mensaje.Error(CodigoError.VERSION_DISTINTA))
        assertThat(mouse.eventos).isEmpty()
        assertThat(sesion.terminada).isTrue()
    }

    @Test
    fun `un mensaje antes de hola es error`() {
        val respuesta = sesion.recibir(Mensaje.Mover(1, 1))

        assertThat(respuesta).containsExactly(Mensaje.Error(CodigoError.SIN_SALUDO))
        assertThat(sesion.terminada).isTrue()
    }

    @Test
    fun `si no se puede crear el mouse contesta error`() {
        val sesion = Sesion(MouseFalso(fallaAlCrear = true), { 0L })

        val respuesta = sesion.recibir(Mensaje.Hola(Contrato.VERSION_PROTOCOLO))

        assertThat(respuesta).containsExactly(Mensaje.Error(CodigoError.SIN_MOUSE_VIRTUAL))
        assertThat(sesion.terminada).isTrue()
    }

    @Test
    fun `mover manda reportes partidos con los botones actuales`() {
        saludada().recibir(Mensaje.Botones(0b001))

        sesion.recibir(Mensaje.Mover(200, -5))

        assertThat(mouse.reportes).containsExactly(
            listOf(1, 0, 0, 0),
            listOf(1, 127, -5, 0),
            listOf(1, 73, 0, 0),
        )
    }

    @Test
    fun `botones manda un reporte sin movimiento y descarta bits de mas`() {
        saludada().recibir(Mensaje.Botones(0xFF))

        assertThat(mouse.reportes).containsExactly(listOf(7, 0, 0, 0))
    }

    @Test
    fun `rueda manda los pasos y los limita a 127`() {
        saludada().recibir(Mensaje.Rueda(-3))
        sesion.recibir(Mensaje.Rueda(-128))

        assertThat(mouse.reportes).containsExactly(listOf(0, 0, 0, -3), listOf(0, 0, 0, -127))
    }

    @Test
    fun `el latido se contesta con eco y la hora del agente`() {
        val respuesta = saludada().recibir(Mensaje.Latido(123_456L))

        assertThat(respuesta).containsExactly(Mensaje.Eco(123_456L, 777L))
    }

    @Test
    fun `chau suelta los botones y quita el mouse`() {
        saludada().recibir(Mensaje.Botones(0b001))

        val respuesta = sesion.recibir(Mensaje.Chau)

        assertThat(respuesta).isEmpty()
        assertThat(sesion.terminada).isTrue()
        assertThat(mouse.eventos).containsExactly("crear", "reporte", "reporte", "destruir")
        assertThat(mouse.reportes.last()).isEqualTo(listOf(0, 0, 0, 0))
    }

    @Test
    fun `un mensaje que solo manda el agente es error`() {
        val respuesta = saludada().recibir(Mensaje.Eco(1, 2))

        assertThat(respuesta).containsExactly(Mensaje.Error(CodigoError.MENSAJE_DESCONOCIDO))
        assertThat(mouse.eventos.last()).isEqualTo("destruir")
    }

    @Test
    fun `terminar dos veces quita el mouse una sola vez`() {
        saludada().terminar()
        sesion.terminar()

        assertThat(mouse.eventos.count { it == "destruir" }).isEqualTo(1)
    }

    @Test
    fun `no recibe mensajes despues de terminar`() {
        saludada().terminar()

        assertThatThrownBy { sesion.recibir(Mensaje.Latido(1)) }.isInstanceOf(IllegalStateException::class.java)
    }
}
