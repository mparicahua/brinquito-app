package dev.brinquito.agente.servidor

/** Doble de [TecladoVirtual] que graba lo que recibe. */
class TecladoFalso(
    private val fallaAlCrear: Boolean = false,
) : TecladoVirtual {
    val eventos = mutableListOf<String>()
    val reportes = mutableListOf<List<Int>>()

    override fun crear() {
        if (fallaAlCrear) throw IllegalStateException("Permission denied")
        eventos += "crear"
    }

    override fun reporte(bytes: ByteArray) {
        eventos += "reporte"
        reportes += bytes.map { it.toInt() and 0xFF }
    }

    override fun destruir() {
        eventos += "destruir"
    }
}
