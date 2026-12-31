package dev.brinquito.agente.servidor

/** Ejecuta [bloque] y descarta cualquier error: para limpiar al cerrar, cuando ya no hay nada que hacer con él. */
internal inline fun sinErrores(bloque: () -> Unit) {
    try {
        bloque()
    } catch (_: Exception) {
        // al cerrar, un error más no cambia nada
    }
}
