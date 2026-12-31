package dev.brinquito.agente.servidor

import dev.brinquito.agente.Contrato
import dev.brinquito.agente.protocolo.Mensaje
import org.assertj.core.api.Assertions.assertThat
import org.junit.jupiter.api.Test

/** El teclado en la sesión del agente (T8.3, RF-9, RF-13). */
class SesionTecladoTest {
    private val mouse = MouseFalso()
    private val teclado = TecladoFalso()
    private val sesion = Sesion(mouse, relojMicros = { 0L }, teclado = teclado)

    private fun saludada(): Sesion = sesion.also { it.recibir(Mensaje.Hola(Contrato.VERSION_PROTOCOLO)) }

    @Test
    fun `hola crea solo el mouse y el teclado espera a TECLADO 1`() {
        saludada()

        assertThat(mouse.eventos).containsExactly("crear")
        assertThat(teclado.eventos).isEmpty()
    }

    @Test
    fun `teclado 1 crea el teclado y teclas manda el reporte de 8 bytes`() {
        saludada().recibir(Mensaje.Teclado(true))

        sesion.recibir(Mensaje.Teclas(0b10, listOf(0x04)))

        assertThat(teclado.eventos).containsExactly("crear", "reporte")
        assertThat(teclado.reportes).containsExactly(listOf(0x02, 0, 0x04, 0, 0, 0, 0, 0))
    }

    @Test
    fun `teclas antes de crear el teclado se ignoran`() {
        val respuesta = saludada().recibir(Mensaje.Teclas(0, listOf(0x04)))

        assertThat(respuesta).isEmpty()
        assertThat(teclado.eventos).isEmpty()
        assertThat(sesion.terminada).isFalse()
    }

    @Test
    fun `teclado 0 suelta todo y quita el teclado sin tocar el mouse`() {
        saludada().recibir(Mensaje.Teclado(true))
        sesion.recibir(Mensaje.Teclas(0, listOf(0x04)))

        sesion.recibir(Mensaje.Teclado(false))

        assertThat(teclado.eventos).containsExactly("crear", "reporte", "reporte", "destruir")
        assertThat(teclado.reportes.last()).containsOnly(0)
        assertThat(mouse.eventos).containsExactly("crear")
        assertThat(sesion.terminada).isFalse()
    }

    @Test
    fun `teclado 1 dos veces lo crea una sola vez`() {
        saludada().recibir(Mensaje.Teclado(true))
        sesion.recibir(Mensaje.Teclado(true))

        assertThat(teclado.eventos).containsExactly("crear")
    }

    @Test
    fun `se puede crear de nuevo despues de quitarlo`() {
        saludada().recibir(Mensaje.Teclado(true))
        sesion.recibir(Mensaje.Teclado(false))
        sesion.recibir(Mensaje.Teclado(true))

        assertThat(teclado.eventos.filter { it != "reporte" }).containsExactly("crear", "destruir", "crear")
    }

    @Test
    fun `si no se puede crear el teclado la sesion sigue con el mouse`() {
        val teclado = TecladoFalso(fallaAlCrear = true)
        val sesion = Sesion(mouse, { 0L }, teclado = teclado)
        sesion.recibir(Mensaje.Hola(Contrato.VERSION_PROTOCOLO))

        val respuesta = sesion.recibir(Mensaje.Teclado(true))
        sesion.recibir(Mensaje.Teclas(0, listOf(4)))

        assertThat(respuesta).isEmpty()
        assertThat(sesion.terminada).isFalse()
        assertThat(teclado.reportes).isEmpty()
    }

    @Test
    fun `al terminar quita tambien el teclado`() {
        saludada().recibir(Mensaje.Teclado(true))
        sesion.recibir(Mensaje.Teclas(0, listOf(0x04)))

        sesion.recibir(Mensaje.Chau)

        assertThat(teclado.eventos.last()).isEqualTo("destruir")
        assertThat(teclado.reportes.last()).containsOnly(0)
    }

    @Test
    fun `una sesion sin teclado ignora los mensajes del teclado`() {
        val sesion = Sesion(mouse, { 0L })
        sesion.recibir(Mensaje.Hola(Contrato.VERSION_PROTOCOLO))

        assertThat(sesion.recibir(Mensaje.Teclado(true))).isEmpty()
        assertThat(sesion.recibir(Mensaje.Teclas(0, listOf(4)))).isEmpty()
        assertThat(sesion.terminada).isFalse()
    }
}
