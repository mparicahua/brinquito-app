package dev.brinquito.agente.portapapeles

import dev.brinquito.agente.protocolo.EstadoPortapapeles
import dev.brinquito.agente.protocolo.Mensaje
import dev.brinquito.agente.protocolo.Tipo

/**
 * Lado del agente del portapapeles (design.md §12.2 y §12.3): escribe lo que manda la PC y, cuando la PC lo pide,
 * contesta con lo que se copió en el celular **solo si cambió** desde la última vez (RF-14.3). Lógica pura sobre
 * [Portapapeles]; nunca lanza, para que un fallo del portapapeles no corte la conexión (RF-17.1).
 *
 * Nunca guarda ni imprime el texto (RNF-8): solo lo compara.
 */
class SincroDelAgente(
    private val android: Portapapeles,
) {
    /** El último texto que tienen los dos lados: el que puso la PC o el que se mandó a la PC. */
    private var ultimoTexto: String? = null

    /** Marca de tiempo del portapapeles la última vez que se miró, para no leerlo si no cambió. */
    private var ultimaMarca: Long? = null

    /** Pone en el celular el texto que copió la PC. Devuelve `false` si Android no lo dejó. */
    fun recibirDeLaPc(texto: String): Boolean =
        try {
            android.escribir(texto)
            ultimoTexto = texto
            ultimaMarca = runCatching { android.marcaDeTiempo() }.getOrNull()
            true
        } catch (e: Exception) {
            System.err.println("brinquito: no pude escribir el portapapeles del celular: ${e.javaClass.simpleName}")
            false
        }

    /** Lo que hay que contestarle a `PEDIR_PORTAPAPELES`. */
    fun pedir(): Mensaje.Portapapeles {
        val contenido: Contenido
        try {
            val marca = android.marcaDeTiempo()
            if (marca != null && marca == ultimaMarca) return estado(EstadoPortapapeles.SIN_CAMBIOS)
            contenido = android.leer()
            ultimaMarca = marca
        } catch (e: Exception) {
            System.err.println("brinquito: no pude leer el portapapeles del celular: ${e.javaClass.simpleName}")
            return estado(EstadoPortapapeles.NO_SE_PUDO)
        }

        if (contenido.sensible) return estado(EstadoPortapapeles.SENSIBLE)
        val texto = contenido.texto?.replace("\r\n", "\n")?.replace('\r', '\n') ?: return estado(EstadoPortapapeles.SIN_TEXTO)
        if (texto == ultimoTexto) return estado(EstadoPortapapeles.SIN_CAMBIOS)
        if (texto.toByteArray(Charsets.UTF_8).size > Tipo.MAXIMO_TEXTO) return estado(EstadoPortapapeles.MUY_GRANDE)
        ultimoTexto = texto
        return Mensaje.Portapapeles(EstadoPortapapeles.TEXTO, texto)
    }

    private fun estado(estado: Int) = Mensaje.Portapapeles(estado, "")
}
