package dev.brinquito.agente.portapapeles

/** Portapapeles de Android en memoria: cuenta las lecturas (cada una haría salir el aviso de Android 12+). */
class PortapapelesFalso : Portapapeles {
    var contenido = Contenido(null)
    var marca: Long? = 0
    var lecturas = 0
    var fallaAlLeer = false
    var fallaAlEscribir = false
    var fallaLaMarca = false
    val escritos = mutableListOf<String>()

    /** Simula que el usuario copió algo en el celular. */
    fun copiar(
        texto: String?,
        sensible: Boolean = false,
    ) {
        contenido = Contenido(texto, sensible)
        marca = (marca ?: 0) + 1
    }

    override fun marcaDeTiempo(): Long? {
        if (fallaLaMarca) error("sin descripción")
        return marca
    }

    override fun leer(): Contenido {
        if (fallaAlLeer) throw SecurityException("Android no dejó leer")
        lecturas++
        return contenido
    }

    override fun escribir(texto: String) {
        if (fallaAlEscribir) throw SecurityException("Android no dejó escribir")
        escritos += texto
        copiar(texto)
    }
}
