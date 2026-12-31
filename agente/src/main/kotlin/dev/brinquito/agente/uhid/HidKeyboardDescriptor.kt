package dev.brinquito.agente.uhid

/**
 * Descriptor de reporte HID de un teclado de arranque (design.md §11.2, ADR 0011): el ejemplo de teclado de la
 * especificación "Device Class Definition for HID 1.11" (apéndice B), con las teclas hasta el código 0xE7.
 *
 * Reporte de entrada de 8 bytes: modificadores (bit 0 Ctrl izq., 1 Shift izq., 2 Alt izq., 3 Win izq., 4 a 7 los
 * derechos), un byte reservado y hasta 6 teclas presionadas (códigos de la página 0x07). Reporte de salida de
 * 1 byte con las luces (Bloq Num, Bloq Mayús, Bloq Despl...), que el agente lee y descarta.
 */
object HidKeyboardDescriptor {
    /** Nombre que ve Android en Ajustes → Teclado físico. No cambiarlo: Android recuerda la distribución por él. */
    const val NOMBRE = "Brinquito Teclado"

    /** Tamaño en bytes de cada reporte de entrada. */
    const val TAMANO_REPORTE = 8

    /** Máximo de teclas comunes presionadas a la vez (además de los modificadores). */
    const val MAXIMO_TECLAS = 6

    private val BYTES =
        intArrayOf(
            0x05,
            0x01, // Usage Page (Generic Desktop)
            0x09,
            0x06, // Usage (Keyboard)
            0xA1,
            0x01, // Collection (Application)
            0x05,
            0x07, //   Usage Page (Keyboard/Keypad)
            0x19,
            0xE0, //   Usage Minimum (Left Control)
            0x29,
            0xE7, //   Usage Maximum (Right GUI)
            0x15,
            0x00, //   Logical Minimum (0)
            0x25,
            0x01, //   Logical Maximum (1)
            0x75,
            0x01, //   Report Size (1)
            0x95,
            0x08, //   Report Count (8)
            0x81,
            0x02, //   Input (Data, Variable, Absolute): 8 modificadores
            0x95,
            0x01, //   Report Count (1)
            0x75,
            0x08, //   Report Size (8)
            0x81,
            0x03, //   Input (Constant): byte reservado
            0x95,
            0x05, //   Report Count (5)
            0x75,
            0x01, //   Report Size (1)
            0x05,
            0x08, //   Usage Page (LEDs)
            0x19,
            0x01, //   Usage Minimum (Num Lock)
            0x29,
            0x05, //   Usage Maximum (Kana)
            0x91,
            0x02, //   Output (Data, Variable, Absolute): 5 luces
            0x95,
            0x01, //   Report Count (1)
            0x75,
            0x03, //   Report Size (3)
            0x91,
            0x03, //   Output (Constant): relleno hasta el byte
            0x95,
            0x06, //   Report Count (6)
            0x75,
            0x08, //   Report Size (8)
            0x15,
            0x00, //   Logical Minimum (0)
            0x26,
            0xE7,
            0x00, //   Logical Maximum (231), en 2 bytes porque es mayor que 127
            0x05,
            0x07, //   Usage Page (Keyboard/Keypad)
            0x19,
            0x00, //   Usage Minimum (0)
            0x29,
            0xE7, //   Usage Maximum (231)
            0x81,
            0x00, //   Input (Data, Array): hasta 6 teclas
            0xC0, // End Collection
        )

    /** Copia del descriptor (cada llamada devuelve un arreglo nuevo). */
    fun bytes(): ByteArray = ByteArray(BYTES.size) { BYTES[it].toByte() }

    /** Reporte de 8 bytes con los [modificadores] y hasta 6 [teclas] (códigos HID de la página 0x07). */
    fun reporte(
        modificadores: Int,
        teclas: List<Int>,
    ): ByteArray {
        require(teclas.size <= MAXIMO_TECLAS) { "Un reporte lleva como máximo $MAXIMO_TECLAS teclas; llegaron ${teclas.size}." }
        val bytes = ByteArray(TAMANO_REPORTE)
        bytes[0] = modificadores.toByte()
        teclas.forEachIndexed { i, tecla -> bytes[2 + i] = tecla.toByte() }
        return bytes
    }
}
