package dev.brinquito.agente.portapapeles

import dev.brinquito.agente.protocolo.EstadoPortapapeles
import dev.brinquito.agente.protocolo.Mensaje
import dev.brinquito.agente.protocolo.Tipo
import org.assertj.core.api.Assertions.assertThat
import org.junit.jupiter.api.Test

/** Qué contesta el agente cuando la PC pide el portapapeles (RF-14.3, RF-15, RF-16.2, RF-17.1; T12.3). */
class SincroDelAgenteTest {
    private val android = PortapapelesFalso()
    private val sincro = SincroDelAgente(android)

    private fun texto(t: String) = Mensaje.Portapapeles(EstadoPortapapeles.TEXTO, t)

    private fun estado(e: Int) = Mensaje.Portapapeles(e, "")

    @Test
    fun `lo que se copio en el celular va a la PC`() {
        android.copiar("Hola desde el celular")

        assertThat(sincro.pedir()).isEqualTo(texto("Hola desde el celular"))
    }

    @Test
    fun `si no cambio la marca de tiempo no lee, asi Android no avisa`() {
        android.copiar("uno")
        sincro.pedir()
        val lecturas = android.lecturas

        assertThat(sincro.pedir()).isEqualTo(estado(EstadoPortapapeles.SIN_CAMBIOS))
        assertThat(android.lecturas).isEqualTo(lecturas)
    }

    @Test
    fun `lo que puso la PC no vuelve como cambio`() {
        sincro.recibirDeLaPc("de la PC")

        assertThat(sincro.pedir()).isEqualTo(estado(EstadoPortapapeles.SIN_CAMBIOS))
        assertThat(android.lecturas).isZero()
        assertThat(android.escritos).containsExactly("de la PC")
    }

    @Test
    fun `sin marca de tiempo lee y compara el texto`() {
        android.marca = null
        android.contenido = Contenido("igual")
        assertThat(sincro.pedir()).isEqualTo(texto("igual"))

        assertThat(sincro.pedir()).isEqualTo(estado(EstadoPortapapeles.SIN_CAMBIOS))
    }

    @Test
    fun `volver a copiar el mismo texto no se manda otra vez`() {
        android.copiar("mismo")
        sincro.pedir()
        android.copiar("mismo")

        assertThat(sincro.pedir()).isEqualTo(estado(EstadoPortapapeles.SIN_CAMBIOS))
    }

    @Test
    fun `lo sensible no sale del celular`() {
        android.copiar("clave123", sensible = true)

        assertThat(sincro.pedir()).isEqualTo(estado(EstadoPortapapeles.SENSIBLE))
    }

    @Test
    fun `una imagen o un portapapeles vacio es sin texto`() {
        android.copiar(null)

        assertThat(sincro.pedir()).isEqualTo(estado(EstadoPortapapeles.SIN_TEXTO))
    }

    @Test
    fun `mas de 256 KiB en UTF-8 es muy grande`() {
        android.copiar("ñ".repeat(Tipo.MAXIMO_TEXTO / 2 + 1))

        assertThat(sincro.pedir()).isEqualTo(estado(EstadoPortapapeles.MUY_GRANDE))
    }

    @Test
    fun `los saltos de linea de Windows o viejos viajan como barra n`() {
        android.copiar("a\r\nb\rc")

        assertThat(sincro.pedir()).isEqualTo(texto("a\nb\nc"))
    }

    @Test
    fun `si Android no deja leer contesta que no se pudo`() {
        android.copiar("x")
        android.fallaAlLeer = true

        assertThat(sincro.pedir()).isEqualTo(estado(EstadoPortapapeles.NO_SE_PUDO))
    }

    @Test
    fun `si falla la marca de tiempo contesta que no se pudo`() {
        android.fallaLaMarca = true

        assertThat(sincro.pedir()).isEqualTo(estado(EstadoPortapapeles.NO_SE_PUDO))
    }

    @Test
    fun `si Android no deja escribir no lanza y lo cuenta`() {
        android.fallaAlEscribir = true

        assertThat(sincro.recibirDeLaPc("x")).isFalse()
        android.fallaAlEscribir = false
        assertThat(sincro.recibirDeLaPc("y")).isTrue()
    }

    @Test
    fun `despues de un error de lectura vuelve a intentar`() {
        android.copiar("tarde")
        android.fallaAlLeer = true
        sincro.pedir()
        android.fallaAlLeer = false

        assertThat(sincro.pedir()).isEqualTo(texto("tarde"))
    }
}
