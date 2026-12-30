package dev.brinquito.agente

/**
 * Punto de entrada del agente, que la PC lanza con
 * `app_process / dev.brinquito.agente.Main <versión>` (design.md §5.1).
 *
 * Todavía no hace nada: se construye en la tarea T2.4. Para probar el mouse virtual hoy, usa
 * [dev.brinquito.agente.prototipo.PruebaUhid] (docs/prototipo-uhid.md).
 */
object Main {
    @JvmStatic
    fun main(args: Array<String>) {
        println("Agente Brinquito, protocolo v${Contrato.VERSION_PROTOCOLO}: aún no implementado (tarea T2.4).")
    }
}
