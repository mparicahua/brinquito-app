package dev.brinquito.agente.portapapeles

/**
 * Arma los argumentos de los métodos de `IClipboard`, que cambian entre versiones de Android (design.md §12.2):
 * Android 10 y 11 piden `(paquete, usuario)`, después se agregó la etiqueta de atribución y, en Android 14, el
 * dispositivo virtual. En vez de una tabla por versión, los argumentos se arman por su tipo. Lógica pura: se prueba
 * en la JVM.
 */
object ArgumentosDeIClipboard {
    /** El paquete del usuario `shell` (uid 2000), que es como corre el agente. */
    const val PAQUETE = "com.android.shell"

    /**
     * Los argumentos para un método con parámetros de [tipos]: primero los [fijos] (por ejemplo, el `ClipData` de
     * `setPrimaryClip`); después, el primer `String` es [PAQUETE], los demás `String` van en `null` y cada `int`
     * es 0 (usuario 0, dispositivo 0). `null` si algún parámetro no se sabe llenar.
     */
    fun armar(
        tipos: List<Class<*>>,
        fijos: List<Any?>,
    ): Array<Any?>? {
        if (tipos.size < fijos.size) return null
        val argumentos = arrayOfNulls<Any?>(tipos.size)
        fijos.forEachIndexed { i, valor ->
            if (valor != null && !tipos[i].isInstance(valor)) return null
            argumentos[i] = valor
        }
        var paquetePuesto = false
        for (i in fijos.size until tipos.size) {
            argumentos[i] =
                when (tipos[i]) {
                    String::class.java -> {
                        if (paquetePuesto) {
                            null
                        } else {
                            paquetePuesto = true
                            PAQUETE
                        }
                    }

                    Int::class.javaPrimitiveType -> {
                        0
                    }

                    else -> {
                        return null
                    }
                }
        }
        return argumentos
    }

    /** Las firmas de un mismo método, de la más larga a la más corta: la más larga es la de la versión más nueva. */
    fun <T : List<Class<*>>> ordenar(firmas: List<T>): List<T> = firmas.sortedByDescending { it.size }
}
