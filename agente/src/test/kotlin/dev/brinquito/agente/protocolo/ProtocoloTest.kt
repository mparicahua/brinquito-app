package dev.brinquito.agente.protocolo

import dev.brinquito.agente.Contrato
import org.assertj.core.api.Assertions.assertThat
import org.assertj.core.api.Assertions.assertThatThrownBy
import org.json.JSONObject
import org.junit.jupiter.api.Test
import org.junit.jupiter.params.ParameterizedTest
import org.junit.jupiter.params.provider.MethodSource
import java.io.File

/** Protocolo de design.md §6 contra los mismos vectores que usan las pruebas de C# (T1.3). */
class ProtocoloTest {
    @ParameterizedTest(name = "{0}")
    @MethodSource("nombres")
    fun `escribe los bytes exactos del vector`(nombre: String) {
        val (mensaje, bytes) = vector(nombre)

        assertThat(EscritorProtocolo.escribir(mensaje)).isEqualTo(bytes)
    }

    @ParameterizedTest(name = "{0}")
    @MethodSource("nombres")
    fun `lee el mensaje del vector`(nombre: String) {
        val (mensaje, bytes) = vector(nombre)
        val lector = LectorProtocolo()

        lector.agregar(bytes)

        assertThat(lector.siguiente()).isEqualTo(mensaje)
        assertThat(lector.siguiente()).isNull()
    }

    @ParameterizedTest(name = "{0}")
    @MethodSource("nombres")
    fun `lee un mensaje partido en trozos de un byte`(nombre: String) {
        val (mensaje, bytes) = vector(nombre)
        val lector = LectorProtocolo()
        var leido: Mensaje? = null

        for (b in bytes) {
            assertThat(leido).isNull()
            lector.agregar(byteArrayOf(b))
            leido = lector.siguiente()
        }

        assertThat(leido).isEqualTo(mensaje)
    }

    @Test
    fun `lee varios mensajes pegados`() {
        val todos = nombres().map { vector(it) }
        val bytes = todos.flatMap { it.second.toList() }.toByteArray()
        val lector = LectorProtocolo()
        val leidos = mutableListOf<Mensaje>()

        repeat(2) {
            bytes.toList().chunked(7).forEach { trozo ->
                val arreglo = trozo.toByteArray()
                lector.agregar(arreglo, 0, arreglo.size)
                while (true) leidos += lector.siguiente() ?: break
            }
        }

        assertThat(leidos).isEqualTo(todos.map { it.first } + todos.map { it.first })
    }

    @Test
    fun `acumula muchos bytes sin leerlos`() {
        val lector = LectorProtocolo()
        val mover = EscritorProtocolo.escribir(Mensaje.Mover(1, 2))
        repeat(1000) { lector.agregar(mover) }

        val leidos = generateSequence { lector.siguiente() }.toList()

        assertThat(leidos).hasSize(1000).allMatch { it == Mensaje.Mover(1, 2) }
    }

    @ParameterizedTest(name = "{0}")
    @MethodSource("invalidos")
    fun `un tipo desconocido es error de protocolo`(nombre: String) {
        val lector = LectorProtocolo()
        lector.agregar(hex(buscar("invalidos", nombre).getString("bytes")))

        assertThatThrownBy { lector.siguiente() }.isInstanceOf(ProtocoloException::class.java)
    }

    @Test
    fun `un texto de 256 KiB cabe y uno mas largo no se escribe`() {
        val maximo = "a".repeat(Tipo.MAXIMO_TEXTO)
        val lector = LectorProtocolo()

        lector.agregar(EscritorProtocolo.escribir(Mensaje.Portapapeles(EstadoPortapapeles.TEXTO, maximo)))

        assertThat(lector.siguiente()).isEqualTo(Mensaje.Portapapeles(EstadoPortapapeles.TEXTO, maximo))
        assertThatThrownBy { EscritorProtocolo.escribir(Mensaje.Portapapeles(EstadoPortapapeles.TEXTO, maximo + "b")) }
            .isInstanceOf(IllegalArgumentException::class.java)
    }

    @Test
    fun `el largo del portapapeles cuenta bytes UTF-8, no letras`() {
        val bytes = EscritorProtocolo.escribir(Mensaje.Portapapeles(EstadoPortapapeles.TEXTO, "ñ"))

        assertThat(bytes.map { it.toInt() and 0xFF }).containsExactly(0x30, 0, 2, 0, 0, 0, 0xC3, 0xB1)
    }

    @Test
    fun `espera el texto completo antes de entregar el portapapeles`() {
        val bytes = EscritorProtocolo.escribir(Mensaje.Portapapeles(EstadoPortapapeles.TEXTO, "Hola"))
        val lector = LectorProtocolo()

        lector.agregar(bytes, 0, bytes.size - 1)
        assertThat(lector.siguiente()).isNull()
        lector.agregar(bytes, bytes.size - 1, 1)

        assertThat(lector.siguiente()).isEqualTo(Mensaje.Portapapeles(EstadoPortapapeles.TEXTO, "Hola"))
    }

    @Test
    fun `la version del protocolo es la de los vectores`() {
        assertThat(Contrato.VERSION_PROTOCOLO).isEqualTo(documento.getInt("versionProtocolo"))
    }

    companion object {
        private val documento = JSONObject(File("../protocolo/vectores.json").readText())

        @JvmStatic
        fun nombres(): List<String> = lista("vectores")

        @JvmStatic
        fun invalidos(): List<String> = lista("invalidos")

        private fun lista(clave: String): List<String> {
            val arreglo = documento.getJSONArray(clave)
            return (0 until arreglo.length()).map { arreglo.getJSONObject(it).getString("nombre") }
        }

        private fun buscar(
            clave: String,
            nombre: String,
        ): JSONObject {
            val arreglo = documento.getJSONArray(clave)
            return (0 until arreglo.length()).map { arreglo.getJSONObject(it) }.first { it.getString("nombre") == nombre }
        }

        private fun vector(nombre: String): Pair<Mensaje, ByteArray> {
            val v = buscar("vectores", nombre)
            val c = v.getJSONObject("campos")
            val mensaje =
                when (val tipo = v.getString("tipo")) {
                    "HOLA" -> Mensaje.Hola(c.getInt("version"))
                    "LISTO" -> Mensaje.Listo(c.getInt("android"), c.getInt("ancho"), c.getInt("alto"))
                    "ERROR" -> Mensaje.Error(c.getInt("codigo"))
                    "MOVER" -> Mensaje.Mover(c.getInt("dx"), c.getInt("dy"))
                    "BOTONES" -> Mensaje.Botones(c.getInt("mascara"))
                    "RUEDA" -> Mensaje.Rueda(c.getInt("pasos"))
                    "LATIDO" -> Mensaje.Latido(c.getLong("marca"))
                    "ECO" -> Mensaje.Eco(c.getLong("marca"), c.getLong("escrito"))
                    "TECLAS" -> teclas(c)
                    "TECLADO" -> Mensaje.Teclado(c.getBoolean("crear"))
                    "PORTAPAPELES" -> Mensaje.Portapapeles(c.getInt("estado"), c.getString("texto"))
                    "PEDIR_PORTAPAPELES" -> Mensaje.PedirPortapapeles
                    "CHAU" -> Mensaje.Chau
                    else -> error("Tipo desconocido en vectores.json: $tipo")
                }
            return mensaje to hex(v.getString("bytes"))
        }

        private fun teclas(c: JSONObject): Mensaje.Teclas {
            val teclas = c.getJSONArray("teclas")
            return Mensaje.Teclas(c.getInt("modificadores"), (0 until teclas.length()).map { teclas.getInt(it) })
        }

        private fun hex(texto: String): ByteArray =
            texto
                .split(' ')
                .filter { it.isNotEmpty() }
                .map { it.toInt(16).toByte() }
                .toByteArray()
    }
}
