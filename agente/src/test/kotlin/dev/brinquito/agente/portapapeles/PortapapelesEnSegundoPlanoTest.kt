package dev.brinquito.agente.portapapeles

import dev.brinquito.agente.protocolo.EstadoPortapapeles
import dev.brinquito.agente.protocolo.Mensaje
import org.assertj.core.api.Assertions.assertThat
import org.junit.jupiter.api.AfterEach
import org.junit.jupiter.api.Test
import java.util.concurrent.CountDownLatch
import java.util.concurrent.TimeUnit

/** El portapapeles se escribe en su propio hilo para no frenar el mouse (traba del PR 10). */
class PortapapelesEnSegundoPlanoTest {
    private val android = PortapapelesFalso()
    private val portapapeles = PortapapelesEnSegundoPlano(SincroDelAgente(android))

    @AfterEach
    fun cerrar() {
        android.bloqueo?.countDown()
        portapapeles.cerrar()
    }

    @Test
    fun `escribir no espera a que Android termine`() {
        android.bloqueo = CountDownLatch(1)
        val inicio = System.nanoTime()

        portapapeles.escribir("grande")

        assertThat(TimeUnit.NANOSECONDS.toMillis(System.nanoTime() - inicio)).isLessThan(500)
        assertThat(android.escritos).isEmpty()
        android.bloqueo!!.countDown()
        assertThat(portapapeles.esperar(2000)).isTrue()
        assertThat(android.escritos).containsExactly("grande")
    }

    @Test
    fun `esperar sin nada pendiente vuelve enseguida`() {
        assertThat(portapapeles.esperar(0)).isTrue()
    }

    @Test
    fun `esperar se rinde al llegar al maximo`() {
        android.bloqueo = CountDownLatch(1)
        portapapeles.escribir("lento")

        assertThat(portapapeles.esperar(50)).isFalse()
    }

    @Test
    fun `pedir va despues de la escritura pendiente`() {
        android.bloqueo = CountDownLatch(1)
        portapapeles.escribir("de la PC")
        val respuesta = arrayOfNulls<Mensaje.Portapapeles>(1)
        val hilo = Thread { respuesta[0] = portapapeles.pedir() }.apply { start() }

        Thread.sleep(50)
        android.bloqueo!!.countDown()
        hilo.join(2000)

        // Lo que acaba de poner la PC no vuelve como cambio.
        assertThat(respuesta[0]).isEqualTo(Mensaje.Portapapeles(EstadoPortapapeles.SIN_CAMBIOS, ""))
    }

    @Test
    fun `despues de cerrar pedir contesta que no se pudo`() {
        portapapeles.cerrar()

        assertThat(portapapeles.pedir()).isEqualTo(Mensaje.Portapapeles(EstadoPortapapeles.NO_SE_PUDO, ""))
        portapapeles.escribir("nada")
    }
}
