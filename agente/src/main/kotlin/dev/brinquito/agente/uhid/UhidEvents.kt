package dev.brinquito.agente.uhid

import java.nio.ByteBuffer
import java.nio.ByteOrder

/**
 * Arma en bytes los eventos que se escriben en `/dev/uhid`, siguiendo `struct uhid_event` de
 * `include/uapi/linux/uhid.h` del kernel de Linux (empaquetada, en el orden de bytes del procesador:
 * *little-endian* en los celulares ARM). Lógica pura: se prueba en la JVM (tarea T2.1).
 */
object UhidEvents {
    // Tipos de evento (enum uhid_event_type).
    const val DESTROY = 1
    const val START = 2
    const val STOP = 3
    const val OPEN = 4
    const val CLOSE = 5
    const val OUTPUT = 6
    const val CREATE2 = 11
    const val INPUT2 = 12

    /** Bus USB (BUS_USB de linux/input.h): lo usa el teclado (design.md §11.2). */
    const val BUS_USB = 0x03

    /** Bus virtual (BUS_VIRTUAL de linux/input.h): lo usa el mouse. */
    const val BUS_VIRTUAL = 0x06

    /** Máximo de bytes de un descriptor o de un reporte (HID_MAX_DESCRIPTOR_SIZE y UHID_DATA_MAX). */
    const val DATOS_MAX = 4096

    // Tamaños de struct uhid_create2_req: name[128], phys[64], uniq[64], rd_size, bus, vendor,
    // product, version, country y rd_data[4096].
    private const val TAMANO_NOMBRE = 128
    private const val TAMANO_PHYS = 64
    private const val TAMANO_UNIQ = 64
    private const val TAMANO_CREATE2 = TAMANO_NOMBRE + TAMANO_PHYS + TAMANO_UNIQ + 2 + 2 + 4 * 4 + DATOS_MAX

    /** sizeof(struct uhid_event): el tipo (4 bytes) y la unión, cuyo miembro más grande es create2 (4372). */
    const val TAMANO_EVENTO = 4 + TAMANO_CREATE2

    /** Lee el tipo de un evento que mandó el kernel. */
    fun tipo(evento: ByteArray): Int = buffer(evento).getInt(0)

    /** `UHID_CREATE2`: registra un dispositivo HID con su [descriptor]. */
    fun create2(
        nombre: String,
        descriptor: ByteArray,
        vendor: Int = 0,
        product: Int = 0,
        bus: Int = BUS_VIRTUAL,
    ): ByteArray {
        require(descriptor.size <= DATOS_MAX) { "El descriptor mide ${descriptor.size} bytes; el máximo es $DATOS_MAX." }
        val nombreBytes = nombre.toByteArray(Charsets.UTF_8)
        require(nombreBytes.size < TAMANO_NOMBRE) { "El nombre no cabe en $TAMANO_NOMBRE bytes." }

        val evento = ByteArray(TAMANO_EVENTO)
        buffer(evento).apply {
            putInt(CREATE2)
            put(nombreBytes) // el resto de name[] queda en 0, que termina la cadena
            position(4 + TAMANO_NOMBRE + TAMANO_PHYS + TAMANO_UNIQ)
            putShort(descriptor.size.toShort())
            putShort(bus.toShort())
            putInt(vendor)
            putInt(product)
            putInt(0) // version
            putInt(0) // country
            put(descriptor)
        }
        return evento
    }

    /** `UHID_INPUT2`: un reporte de entrada, por ejemplo los 4 bytes del mouse. */
    fun input2(reporte: ByteArray): ByteArray {
        require(reporte.size <= DATOS_MAX) { "El reporte mide ${reporte.size} bytes; el máximo es $DATOS_MAX." }
        val evento = ByteArray(TAMANO_EVENTO)
        buffer(evento).apply {
            putInt(INPUT2)
            putShort(reporte.size.toShort())
            put(reporte)
        }
        return evento
    }

    /** `UHID_DESTROY`: quita el dispositivo; Android deja de mostrar el puntero. */
    fun destroy(): ByteArray {
        val evento = ByteArray(TAMANO_EVENTO)
        buffer(evento).putInt(DESTROY)
        return evento
    }

    /**
     * Reporte de 4 bytes del mouse de [HidMouseDescriptor]: [botones] (bit 0 izquierdo, 1 derecho, 2 central),
     * [dx], [dy] y [rueda], cada uno entre −127 y 127.
     */
    fun reporteMouse(
        botones: Int,
        dx: Int,
        dy: Int,
        rueda: Int = 0,
    ): ByteArray {
        require(botones in 0..0b111) { "Botones fuera de rango: $botones" }
        require(dx in -127..127 && dy in -127..127 && rueda in -127..127) {
            "Movimiento fuera de rango (−127 a 127): dx=$dx dy=$dy rueda=$rueda"
        }
        return byteArrayOf(botones.toByte(), dx.toByte(), dy.toByte(), rueda.toByte())
    }

    private fun buffer(bytes: ByteArray): ByteBuffer = ByteBuffer.wrap(bytes).order(ByteOrder.LITTLE_ENDIAN)
}
