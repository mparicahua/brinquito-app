package dev.brinquito.agente.uhid

/**
 * Parte un movimiento grande en reportes HID de 4 bytes, cada eje entre −127 y 127 (T2.2, RF-4.2).
 * La suma de los reportes es exactamente el movimiento pedido y todos llevan los mismos [botones],
 * así un arrastre no se suelta a la mitad.
 */
object Particion {
    const val MAXIMO = 127

    fun reportes(
        dx: Int,
        dy: Int,
        botones: Int,
    ): List<ByteArray> {
        var restanX = dx
        var restanY = dy
        val reportes = mutableListOf<ByteArray>()
        do {
            val x = restanX.coerceIn(-MAXIMO, MAXIMO)
            val y = restanY.coerceIn(-MAXIMO, MAXIMO)
            reportes += UhidEvents.reporteMouse(botones = botones, dx = x, dy = y)
            restanX -= x
            restanY -= y
        } while (restanX != 0 || restanY != 0)
        return reportes
    }
}
