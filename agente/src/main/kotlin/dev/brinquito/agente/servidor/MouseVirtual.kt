package dev.brinquito.agente.servidor

/** El mouse HID virtual que ve Android. En el equipo es [dev.brinquito.agente.servidor.MouseUhid]; en las pruebas, un doble. */
interface MouseVirtual {
    /** Registra el mouse. Lanza una excepción si no se puede (por ejemplo, sin permiso en `/dev/uhid`). */
    fun crear()

    /** Manda un reporte de 4 bytes: botones, dx, dy, rueda. */
    fun reporte(bytes: ByteArray)

    /** Quita el mouse: Android deja de dibujar el puntero. Se puede llamar varias veces. */
    fun destruir()
}
