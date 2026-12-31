package dev.brinquito.agente.servidor

import dev.brinquito.agente.Contrato
import dev.brinquito.agente.protocolo.EscritorProtocolo
import dev.brinquito.agente.protocolo.LectorProtocolo
import dev.brinquito.agente.protocolo.Mensaje
import org.assertj.core.api.Assertions.assertThat
import org.junit.jupiter.api.Test
import java.io.ByteArrayInputStream
import java.io.ByteArrayOutputStream
import java.io.InputStream

/** Bucle de la conexión con bytes de verdad, sin socket (T2.4). */
class ServidorTest {
    private val mouse = MouseFalso()
    private val sesion = Sesion(mouse, { 5L }, android = 14)

    private fun bytes(vararg mensajes: Mensaje) = mensajes.flatMap { EscritorProtocolo.escribir(it).toList() }.toByteArray()

    private fun respuestas(salida: ByteArrayOutputStream): List<Mensaje> {
        val lector = LectorProtocolo()
        lector.agregar(salida.toByteArray())
        return generateSequence { lector.siguiente() }.toList()
    }

    @Test
    fun `saluda, mueve, contesta el latido y quita el mouse cuando la PC cierra`() {
        val salida = ByteArrayOutputStream()
        val entrada = ByteArrayInputStream(bytes(Mensaje.Hola(Contrato.VERSION_PROTOCOLO), Mensaje.Mover(3, 4), Mensaje.Latido(9)))

        Servidor.atender(entrada, salida, sesion)

        assertThat(respuestas(salida)).containsExactly(Mensaje.Listo(14, 0, 0), Mensaje.Eco(9, 5))
        assertThat(mouse.reportes).contains(listOf(0, 3, 4, 0))
        assertThat(mouse.eventos.last()).isEqualTo("destruir")
    }

    @Test
    fun `lee mensajes que llegan partidos en trozos de un byte`() {
        val todo = bytes(Mensaje.Hola(Contrato.VERSION_PROTOCOLO), Mensaje.Mover(-1, 1))
        val salida = ByteArrayOutputStream()

        Servidor.atender(DeUnByte(todo), salida, sesion)

        assertThat(mouse.reportes.first()).isEqualTo(listOf(0, -1, 1, 0))
    }

    @Test
    fun `chau termina aunque sigan llegando bytes`() {
        val salida = ByteArrayOutputStream()
        val entrada = ByteArrayInputStream(bytes(Mensaje.Hola(Contrato.VERSION_PROTOCOLO), Mensaje.Chau, Mensaje.Mover(1, 1)))

        Servidor.atender(entrada, salida, sesion)

        assertThat(mouse.reportes.filter { it[1] == 1 }).isEmpty()
        assertThat(sesion.terminada).isTrue()
    }

    @Test
    fun `un tipo desconocido contesta error y cierra`() {
        val salida = ByteArrayOutputStream()
        val entrada = ByteArrayInputStream(bytes(Mensaje.Hola(Contrato.VERSION_PROTOCOLO)) + byteArrayOf(0x55))

        Servidor.atender(entrada, salida, sesion)

        assertThat(respuestas(salida).last()).isEqualTo(Mensaje.Error(2))
        assertThat(mouse.eventos.last()).isEqualTo("destruir")
    }

    /** Entrega los bytes de uno en uno, como un TCP muy lento. */
    private class DeUnByte(
        private val datos: ByteArray,
    ) : InputStream() {
        private var i = 0

        override fun read(): Int = if (i < datos.size) datos[i++].toInt() and 0xFF else -1

        override fun read(
            b: ByteArray,
            off: Int,
            len: Int,
        ): Int {
            if (i >= datos.size) return -1
            b[off] = datos[i++]
            return 1
        }
    }
}
