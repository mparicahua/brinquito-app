package dev.brinquito.agente.servidor

/** Doble de [MouseVirtual] que graba lo que recibe. */
class MouseFalso(
    private val fallaAlCrear: Boolean = false,
) : MouseVirtual {
    val eventos = mutableListOf<String>()
    val reportes = mutableListOf<List<Int>>()

    override fun crear() {
        if (fallaAlCrear) throw IllegalStateException("Permission denied")
        eventos += "crear"
    }

    override fun reporte(bytes: ByteArray) {
        eventos += "reporte"
        reportes += bytes.map { it.toInt() }
    }

    override fun destruir() {
        eventos += "destruir"
    }
}
