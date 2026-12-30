package dev.brinquito.agente.uhid

/**
 * Descriptor de reporte HID de un mouse de 3 botones con X, Y y rueda relativos (design.md §5.2).
 *
 * Es el ejemplo de mouse de la especificación "Device Class Definition for HID 1.11" (apéndice E)
 * con la rueda añadida. Cada reporte mide 4 bytes: botones, dx, dy, rueda (los tres últimos con signo).
 */
object HidMouseDescriptor {
    /** Tamaño en bytes de cada reporte de entrada. */
    const val TAMANO_REPORTE = 4

    private val BYTES =
        intArrayOf(
            0x05,
            0x01, // Usage Page (Generic Desktop)
            0x09,
            0x02, // Usage (Mouse)
            0xA1,
            0x01, // Collection (Application)
            0x09,
            0x01, //   Usage (Pointer)
            0xA1,
            0x00, //   Collection (Physical)
            0x05,
            0x09, //     Usage Page (Button)
            0x19,
            0x01, //     Usage Minimum (1)
            0x29,
            0x03, //     Usage Maximum (3)
            0x15,
            0x00, //     Logical Minimum (0)
            0x25,
            0x01, //     Logical Maximum (1)
            0x95,
            0x03, //     Report Count (3)
            0x75,
            0x01, //     Report Size (1)
            0x81,
            0x02, //     Input (Data, Variable, Absolute): 3 botones
            0x95,
            0x01, //     Report Count (1)
            0x75,
            0x05, //     Report Size (5)
            0x81,
            0x03, //     Input (Constant): relleno hasta el byte
            0x05,
            0x01, //     Usage Page (Generic Desktop)
            0x09,
            0x30, //     Usage (X)
            0x09,
            0x31, //     Usage (Y)
            0x09,
            0x38, //     Usage (Wheel)
            0x15,
            0x81, //     Logical Minimum (-127)
            0x25,
            0x7F, //     Logical Maximum (127)
            0x75,
            0x08, //     Report Size (8)
            0x95,
            0x03, //     Report Count (3)
            0x81,
            0x06, //     Input (Data, Variable, Relative): X, Y, rueda
            0xC0, //   End Collection
            0xC0, // End Collection
        )

    /** Copia del descriptor (cada llamada devuelve un arreglo nuevo). */
    fun bytes(): ByteArray = ByteArray(BYTES.size) { BYTES[it].toByte() }
}
