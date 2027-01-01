package dev.brinquito.agente.protocolo

/** Tipos de mensaje: el primer byte de cada mensaje (design.md §6). Los mismos que `TipoMensaje` en C#. */
object Tipo {
    const val HOLA = 0x01
    const val LISTO = 0x02
    const val ERROR = 0x03
    const val MOVER = 0x10
    const val BOTONES = 0x11
    const val RUEDA = 0x12
    const val TECLAS = 0x13
    const val TECLADO = 0x14
    const val PORTAPAPELES = 0x30
    const val PEDIR_PORTAPAPELES = 0x31
    const val LATIDO = 0x20
    const val ECO = 0x21
    const val CHAU = 0x7F

    /** Cabecera de `PORTAPAPELES`: tipo, estado (u8) y largo del texto (u32). El texto va después (ADR 0014). */
    const val CABECERA_PORTAPAPELES = 6

    /** Largo máximo del texto de `PORTAPAPELES`, en bytes UTF-8 (RF-15.3). */
    const val MAXIMO_TEXTO = 262_144

    /**
     * Tamaño total de un mensaje de [tipo], o 0 si el tipo no existe. Para `PORTAPAPELES`, que es de largo variable,
     * es el tamaño de la cabecera.
     */
    fun tamano(tipo: Int): Int =
        when (tipo) {
            HOLA -> 3
            LISTO -> 6
            ERROR -> 2
            MOVER -> 5
            BOTONES -> 2
            RUEDA -> 2
            TECLAS -> 8
            TECLADO -> 2
            PORTAPAPELES -> CABECERA_PORTAPAPELES
            PEDIR_PORTAPAPELES -> 1
            LATIDO -> 9
            ECO -> 17
            CHAU -> 1
            else -> 0
        }
}

/** Qué trae un mensaje `PORTAPAPELES` (design.md §12.4). Los mismos valores que `EstadoPortapapeles` en C#. */
object EstadoPortapapeles {
    /** Trae texto. Es el único estado que manda la PC. */
    const val TEXTO = 0

    /** El portapapeles no cambió desde la última vez. */
    const val SIN_CAMBIOS = 1

    /** Lo copiado no es texto (por ejemplo, una imagen). */
    const val SIN_TEXTO = 2

    /** Android lo marcó como sensible (RF-16.2). */
    const val SENSIBLE = 3

    /** Pasa de 256 KiB (RF-15.3). */
    const val MUY_GRANDE = 4

    /** No se pudo leer (RF-17.1). */
    const val NO_SE_PUDO = 5
}

/** Por qué el agente rechaza la conexión. Los mismos códigos que `CodigoError` en C#. */
object CodigoError {
    const val VERSION_DISTINTA = 1
    const val MENSAJE_DESCONOCIDO = 2
    const val SIN_SALUDO = 3
    const val SIN_MOUSE_VIRTUAL = 4
}

/** Un mensaje del protocolo entre la PC y el agente (design.md §6). */
sealed interface Mensaje {
    /** PC → agente: saludo con la versión del protocolo. */
    data class Hola(
        val version: Int,
    ) : Mensaje

    /** Agente → PC: el mouse virtual está listo. Ancho y alto en 0 si no se conocen. */
    data class Listo(
        val android: Int,
        val ancho: Int,
        val alto: Int,
    ) : Mensaje

    /** Agente → PC: error; después el agente cierra la conexión. */
    data class Error(
        val codigo: Int,
    ) : Mensaje

    /** PC → agente: movimiento relativo, entre −32768 y 32767 por eje. */
    data class Mover(
        val dx: Int,
        val dy: Int,
    ) : Mensaje

    /** PC → agente: estado completo de los botones (bit 0 izquierdo, 1 derecho, 2 central). */
    data class Botones(
        val mascara: Int,
    ) : Mensaje

    /** PC → agente: pasos de rueda, positivo hacia arriba. */
    data class Rueda(
        val pasos: Int,
    ) : Mensaje

    /**
     * PC → agente (hito 2): estado completo del teclado: [modificadores] en bits y hasta 6 [teclas] presionadas,
     * con sus códigos HID de la página 0x07 (design.md §11).
     */
    data class Teclas(
        val modificadores: Int,
        val teclas: List<Int>,
    ) : Mensaje

    /** PC → agente (hito 2): crear (`true`) o quitar (`false`) "Brinquito Teclado" (RF-13). */
    data class Teclado(
        val crear: Boolean,
    ) : Mensaje

    /**
     * Ambos sentidos (hito 3): el texto del portapapeles, o por qué no viene ([estado], ver [EstadoPortapapeles]).
     * Si el estado no es `TEXTO`, el texto va vacío.
     */
    data class Portapapeles(
        val estado: Int,
        val texto: String,
    ) : Mensaje

    /** PC → agente (hito 3): pide el portapapeles del celular; el agente contesta un `PORTAPAPELES`. */
    data object PedirPortapapeles : Mensaje

    /** Latido con la marca de tiempo de la PC en µs. */
    data class Latido(
        val marca: Long,
    ) : Mensaje

    /** Agente → PC: la marca del latido y la hora del agente en µs. */
    data class Eco(
        val marca: Long,
        val escrito: Long,
    ) : Mensaje

    /** PC → agente: fin de la conexión. */
    data object Chau : Mensaje
}

/** Los bytes recibidos no siguen el protocolo. */
class ProtocoloException(
    mensaje: String,
) : RuntimeException(mensaje)
