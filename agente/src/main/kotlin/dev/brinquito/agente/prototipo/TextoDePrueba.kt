package dev.brinquito.agente.prototipo

/**
 * Lo que escribe [PruebaTeclado] (tarea T7.1): "Hola ñ @ á" con las posiciones de un teclado en español de
 * Latinoamérica. Si en el celular se eligió *Español (Latinoamérica)* para "Brinquito Teclado", sale ese texto; con
 * otra distribución salen otros signos, y así se ve si Android aplicó la distribución.
 */
object TextoDePrueba {
    /** Lo que debería verse con *Español (Latinoamérica)*. */
    const val ESPERADO = "Hola ñ @ á"

    private const val SHIFT_IZQUIERDO = 0x02
    private const val ALT_DERECHO = 0x40 // AltGr

    /** Una pulsación: modificadores y tecla (código HID de la página 0x07). */
    data class Pulsacion(
        val modificadores: Int,
        val tecla: Int,
    )

    val pulsaciones: List<Pulsacion> =
        listOf(
            Pulsacion(SHIFT_IZQUIERDO, 0x0B), // H
            Pulsacion(0, 0x12), // o
            Pulsacion(0, 0x0F), // l
            Pulsacion(0, 0x04), // a
            Pulsacion(0, 0x2C), // espacio
            Pulsacion(0, 0x33), // ñ (a la derecha de la L)
            Pulsacion(0, 0x2C),
            Pulsacion(ALT_DERECHO, 0x14), // AltGr + Q = @ en Latinoamérica
            Pulsacion(0, 0x2C),
            Pulsacion(0, 0x2F), // tilde (tecla muerta, a la derecha de la P)
            Pulsacion(0, 0x04), // a → á
        )

    /** Reportes que hay que mandar, en orden: cada pulsación baja la tecla y la suelta. */
    fun reportes(): List<Pair<Int, List<Int>>> =
        pulsaciones.flatMap { p ->
            listOf(p.modificadores to listOf(p.tecla), p.modificadores to emptyList(), 0 to emptyList())
        }
}
