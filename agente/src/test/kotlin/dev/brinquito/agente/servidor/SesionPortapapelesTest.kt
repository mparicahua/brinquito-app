package dev.brinquito.agente.servidor

import dev.brinquito.agente.Contrato
import dev.brinquito.agente.portapapeles.PortapapelesEnSegundoPlano
import dev.brinquito.agente.portapapeles.PortapapelesFalso
import dev.brinquito.agente.portapapeles.SincroDelAgente
import dev.brinquito.agente.protocolo.EstadoPortapapeles
import dev.brinquito.agente.protocolo.Mensaje
import org.assertj.core.api.Assertions.assertThat
import org.junit.jupiter.api.AfterEach
import org.junit.jupiter.api.Test
import java.util.concurrent.CountDownLatch

/** El portapapeles en la sesión del agente (T12.3, RF-14, RF-17.1). */
class SesionPortapapelesTest {
    private val mouse = MouseFalso()
    private val teclado = TecladoFalso()
    private val android = PortapapelesFalso()
    private val portapapeles = PortapapelesEnSegundoPlano(SincroDelAgente(android))
    private val sesion = Sesion(mouse, relojMicros = { 0L }, teclado = teclado, portapapeles = portapapeles)

    @AfterEach
    fun cerrar() {
        android.bloqueo?.countDown()
        portapapeles.cerrar()
    }

    private fun saludada(): Sesion = sesion.also { it.recibir(Mensaje.Hola(Contrato.VERSION_PROTOCOLO)) }

    @Test
    fun `el texto de la PC queda en el portapapeles del celular`() {
        val respuesta = saludada().recibir(Mensaje.Portapapeles(EstadoPortapapeles.TEXTO, "de la PC"))

        assertThat(respuesta).isEmpty()
        assertThat(portapapeles.esperar(2000)).isTrue()
        assertThat(android.escritos).containsExactly("de la PC")
    }

    @Test
    fun `pedir contesta con lo copiado en el celular`() {
        android.copiar("del celular")

        val respuesta = saludada().recibir(Mensaje.PedirPortapapeles)

        assertThat(respuesta).containsExactly(Mensaje.Portapapeles(EstadoPortapapeles.TEXTO, "del celular"))
    }

    @Test
    fun `un fallo del portapapeles no corta la sesion y pedir siempre tiene respuesta`() {
        android.fallaAlEscribir = true
        android.fallaAlLeer = true
        android.copiar("x")
        saludada().recibir(Mensaje.Portapapeles(EstadoPortapapeles.TEXTO, "y"))

        val respuesta = sesion.recibir(Mensaje.PedirPortapapeles)

        assertThat(respuesta).containsExactly(Mensaje.Portapapeles(EstadoPortapapeles.NO_SE_PUDO, ""))
        assertThat(sesion.terminada).isFalse()
    }

    @Test
    fun `sin portapapeles pedir contesta que no se pudo`() {
        val sinPortapapeles = Sesion(mouse, relojMicros = { 0L })
        sinPortapapeles.recibir(Mensaje.Hola(Contrato.VERSION_PROTOCOLO))

        assertThat(sinPortapapeles.recibir(Mensaje.PedirPortapapeles))
            .containsExactly(Mensaje.Portapapeles(EstadoPortapapeles.NO_SE_PUDO, ""))
    }

    @Test
    fun `un portapapeles de la PC que no es texto se ignora`() {
        saludada().recibir(Mensaje.Portapapeles(EstadoPortapapeles.SIN_CAMBIOS, ""))

        assertThat(android.escritos).isEmpty()
        assertThat(sesion.terminada).isFalse()
    }

    @Test
    fun `mientras se escribe un texto grande el mouse sigue moviendose`() {
        android.bloqueo = CountDownLatch(1)
        saludada().recibir(Mensaje.Portapapeles(EstadoPortapapeles.TEXTO, "grande"))

        sesion.recibir(Mensaje.Mover(5, 3))

        assertThat(mouse.eventos).containsExactly("crear", "reporte")
        assertThat(android.escritos).isEmpty()
    }

    @Test
    fun `una tecla espera a que el texto este puesto`() {
        android.bloqueo = CountDownLatch(1)
        saludada().recibir(Mensaje.Teclado(true))
        sesion.recibir(Mensaje.Portapapeles(EstadoPortapapeles.TEXTO, "nuevo"))
        val tecla = Thread { sesion.recibir(Mensaje.Teclas(0x01, listOf(0x19))) }.apply { start() }

        Thread.sleep(100)
        assertThat(teclado.reportes).isEmpty()
        android.bloqueo!!.countDown()
        tecla.join(2000)

        assertThat(android.escritos).containsExactly("nuevo")
        assertThat(teclado.reportes).hasSize(1)
    }

    @Test
    fun `una tecla no espera mas del maximo si Android no responde`() {
        val corta = Sesion(mouse, relojMicros = { 0L }, teclado = teclado, portapapeles = portapapeles, esperaDelPortapapelesMs = 50)
        android.bloqueo = CountDownLatch(1)
        corta.recibir(Mensaje.Hola(Contrato.VERSION_PROTOCOLO))
        corta.recibir(Mensaje.Teclado(true))
        corta.recibir(Mensaje.Portapapeles(EstadoPortapapeles.TEXTO, "lento"))

        corta.recibir(Mensaje.Teclas(0, listOf(0x04)))

        assertThat(teclado.reportes).hasSize(1)
    }

    @Test
    fun `pedir antes del saludo es un error`() {
        assertThat(sesion.recibir(Mensaje.PedirPortapapeles)).hasSize(1).allMatch { it is Mensaje.Error }
    }
}
