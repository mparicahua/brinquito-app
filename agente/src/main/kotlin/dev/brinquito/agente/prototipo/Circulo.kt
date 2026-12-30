package dev.brinquito.agente.prototipo

import kotlin.math.PI
import kotlin.math.cos
import kotlin.math.roundToInt
import kotlin.math.sin

/** Un paso de movimiento relativo del mouse. */
data class Paso(
    val dx: Int,
    val dy: Int,
)

/**
 * Pasos relativos para dibujar un círculo con el puntero. Se calculan desde la posición absoluta redondeada,
 * así cada vuelta suma exactamente (0, 0) y el puntero termina donde empezó.
 */
object Circulo {
    fun pasos(
        radio: Int,
        pasosPorVuelta: Int,
        vueltas: Int,
    ): List<Paso> {
        require(radio > 0 && pasosPorVuelta >= 4 && vueltas >= 1) { "Parámetros inválidos" }
        val total = pasosPorVuelta * vueltas
        var anteriorX = radio
        var anteriorY = 0
        return (1..total).map { i ->
            val angulo = 2 * PI * i / pasosPorVuelta
            val x = (radio * cos(angulo)).roundToInt()
            val y = (radio * sin(angulo)).roundToInt()
            Paso(x - anteriorX, y - anteriorY).also {
                anteriorX = x
                anteriorY = y
            }
        }
    }
}
