package dev.brinquito.agente.servidor

import dev.brinquito.agente.Contrato
import dev.brinquito.agente.portapapeles.PortapapelesFalso
import dev.brinquito.agente.portapapeles.SincroDelAgente
import dev.brinquito.agente.protocolo.EstadoPortapapeles
import dev.brinquito.agente.protocolo.Mensaje
import org.assertj.core.api.Assertions.assertThat
import org.junit.jupiter.api.Test

/** El portapapeles en la sesión del agente (T12.3, RF-14, RF-17.1). */
class SesionPortapapelesTest {
    private val mouse = MouseFalso()
    private val android = PortapapelesFalso()
    private val sesion = Sesion(mouse, relojMicros = { 0L }, portapapeles = SincroDelAgente(android))

    private fun saludada(): Sesion = sesion.also { it.recibir(Mensaje.Hola(Contrato.VERSION_PROTOCOLO)) }

    @Test
    fun `el texto de la PC queda en el portapapeles del celular`() {
        val respuesta = saludada().recibir(Mensaje.Portapapeles(EstadoPortapapeles.TEXTO, "de la PC"))

        assertThat(respuesta).isEmpty()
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
    fun `pedir antes del saludo es un error`() {
        assertThat(sesion.recibir(Mensaje.PedirPortapapeles)).hasSize(1).allMatch { it is Mensaje.Error }
    }
}
