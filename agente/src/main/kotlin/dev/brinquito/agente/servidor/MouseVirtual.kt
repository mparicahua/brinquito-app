package dev.brinquito.agente.servidor

/** Un dispositivo HID virtual que ve Android: se crea, recibe reportes y se quita. */
interface DispositivoVirtual {
    /** Registra el dispositivo. Lanza una excepción si no se puede (por ejemplo, sin permiso en `/dev/uhid`). */
    fun crear()

    /** Manda un reporte de entrada. */
    fun reporte(bytes: ByteArray)

    /** Quita el dispositivo. Se puede llamar varias veces. */
    fun destruir()
}

/** El mouse HID virtual (reportes de 4 bytes: botones, dx, dy, rueda). En el equipo es [MouseUhid]. */
interface MouseVirtual : DispositivoVirtual

/** El teclado HID virtual del hito 2 (reportes de 8 bytes, design.md §11). En el equipo es [TecladoUhid]. */
interface TecladoVirtual : DispositivoVirtual
