package dev.brinquito.agente.protocolo

import java.nio.ByteBuffer
import java.nio.ByteOrder
import java.nio.charset.StandardCharsets

/** Convierte mensajes en bytes (little-endian, tamaño fijo por tipo salvo `PORTAPAPELES`; design.md §6 y §12.4). */
object EscritorProtocolo {
    fun escribir(mensaje: Mensaje): ByteArray {
        if (mensaje is Mensaje.Portapapeles) return escribirPortapapeles(mensaje)
        val tipo =
            when (mensaje) {
                is Mensaje.Hola -> Tipo.HOLA
                is Mensaje.Listo -> Tipo.LISTO
                is Mensaje.Error -> Tipo.ERROR
                is Mensaje.Mover -> Tipo.MOVER
                is Mensaje.Botones -> Tipo.BOTONES
                is Mensaje.Rueda -> Tipo.RUEDA
                is Mensaje.Teclas -> Tipo.TECLAS
                is Mensaje.Teclado -> Tipo.TECLADO
                is Mensaje.Portapapeles -> Tipo.PORTAPAPELES
                Mensaje.PedirPortapapeles -> Tipo.PEDIR_PORTAPAPELES
                is Mensaje.Latido -> Tipo.LATIDO
                is Mensaje.Eco -> Tipo.ECO
                Mensaje.Chau -> Tipo.CHAU
            }
        val bytes = ByteArray(Tipo.tamano(tipo))
        val b = ByteBuffer.wrap(bytes).order(ByteOrder.LITTLE_ENDIAN)
        b.put(tipo.toByte())
        when (mensaje) {
            is Mensaje.Hola -> b.putShort(mensaje.version.toShort())
            is Mensaje.Listo -> b.put(mensaje.android.toByte()).putShort(mensaje.ancho.toShort()).putShort(mensaje.alto.toShort())
            is Mensaje.Error -> b.put(mensaje.codigo.toByte())
            is Mensaje.Mover -> b.putShort(mensaje.dx.toShort()).putShort(mensaje.dy.toShort())
            is Mensaje.Botones -> b.put(mensaje.mascara.toByte())
            is Mensaje.Rueda -> b.put(mensaje.pasos.toByte())
            is Mensaje.Teclas -> escribirTeclas(b, mensaje)
            is Mensaje.Teclado -> b.put(if (mensaje.crear) 1 else 0)
            is Mensaje.Portapapeles, Mensaje.PedirPortapapeles -> Unit
            is Mensaje.Latido -> b.putLong(mensaje.marca)
            is Mensaje.Eco -> b.putLong(mensaje.marca).putLong(mensaje.escrito)
            Mensaje.Chau -> Unit
        }
        return bytes
    }

    private fun escribirPortapapeles(mensaje: Mensaje.Portapapeles): ByteArray {
        val texto = mensaje.texto.toByteArray(StandardCharsets.UTF_8)
        require(texto.size <= Tipo.MAXIMO_TEXTO) { "El texto del portapapeles pasa de ${Tipo.MAXIMO_TEXTO} bytes." }
        val bytes = ByteArray(Tipo.CABECERA_PORTAPAPELES + texto.size)
        ByteBuffer
            .wrap(bytes)
            .order(ByteOrder.LITTLE_ENDIAN)
            .put(Tipo.PORTAPAPELES.toByte())
            .put(mensaje.estado.toByte())
            .putInt(texto.size)
            .put(texto)
        return bytes
    }

    private fun escribirTeclas(
        b: ByteBuffer,
        mensaje: Mensaje.Teclas,
    ) {
        require(mensaje.teclas.size <= 6) { "TECLAS lleva como máximo 6 teclas." }
        b.put(mensaje.modificadores.toByte())
        mensaje.teclas.forEach { b.put(it.toByte()) }
    }
}

/**
 * Arma mensajes con los bytes que llegan del socket, que pueden venir partidos o pegados.
 * [agregar] junta los trozos y [siguiente] entrega un mensaje completo o `null`.
 */
class LectorProtocolo {
    private var buffer = ByteArray(256)
    private var inicio = 0
    private var fin = 0

    fun agregar(
        datos: ByteArray,
        desde: Int = 0,
        cantidad: Int = datos.size,
    ) {
        if (fin + cantidad > buffer.size) {
            val pendientes = fin - inicio
            if (pendientes + cantidad > buffer.size) {
                buffer = buffer.copyOf(maxOf(buffer.size * 2, pendientes + cantidad))
            }
            System.arraycopy(buffer, inicio, buffer, 0, pendientes)
            inicio = 0
            fin = pendientes
        }
        System.arraycopy(datos, desde, buffer, fin, cantidad)
        fin += cantidad
    }

    /** El siguiente mensaje completo, o `null` si faltan bytes. Lanza [ProtocoloException] con un tipo desconocido. */
    fun siguiente(): Mensaje? {
        if (fin == inicio) return null
        val tipo = buffer[inicio].toInt() and 0xFF
        val tamano = Tipo.tamano(tipo)
        if (tamano == 0) throw ProtocoloException("Tipo de mensaje desconocido: 0x%02X".format(tipo))
        if (fin - inicio < tamano) return null
        if (tipo == Tipo.PORTAPAPELES) return leerPortapapeles()
        val b = ByteBuffer.wrap(buffer, inicio + 1, tamano - 1).order(ByteOrder.LITTLE_ENDIAN)
        val mensaje =
            when (tipo) {
                Tipo.HOLA -> Mensaje.Hola(b.short.toInt() and 0xFFFF)
                Tipo.LISTO -> Mensaje.Listo(b.get().toInt() and 0xFF, b.short.toInt() and 0xFFFF, b.short.toInt() and 0xFFFF)
                Tipo.ERROR -> Mensaje.Error(b.get().toInt() and 0xFF)
                Tipo.MOVER -> Mensaje.Mover(b.short.toInt(), b.short.toInt())
                Tipo.BOTONES -> Mensaje.Botones(b.get().toInt() and 0xFF)
                Tipo.RUEDA -> Mensaje.Rueda(b.get().toInt())
                Tipo.TECLAS -> leerTeclas(b)
                Tipo.TECLADO -> Mensaje.Teclado(b.get().toInt() != 0)
                Tipo.PEDIR_PORTAPAPELES -> Mensaje.PedirPortapapeles
                Tipo.LATIDO -> Mensaje.Latido(b.long)
                Tipo.ECO -> Mensaje.Eco(b.long, b.long)
                else -> Mensaje.Chau
            }
        consumir(tamano)
        return mensaje
    }

    /** `PORTAPAPELES` tiene largo variable: la cabecera dice cuánto texto sigue (ADR 0014). */
    private fun leerPortapapeles(): Mensaje? {
        val cabecera = ByteBuffer.wrap(buffer, inicio + 1, Tipo.CABECERA_PORTAPAPELES - 1).order(ByteOrder.LITTLE_ENDIAN)
        val estado = cabecera.get().toInt() and 0xFF
        val largo = cabecera.int.toLong() and 0xFFFFFFFFL
        if (largo > Tipo.MAXIMO_TEXTO) throw ProtocoloException("Texto del portapapeles demasiado largo: $largo bytes")
        val total = Tipo.CABECERA_PORTAPAPELES + largo.toInt()
        if (fin - inicio < total) return null
        val texto = String(buffer, inicio + Tipo.CABECERA_PORTAPAPELES, largo.toInt(), StandardCharsets.UTF_8)
        consumir(total)
        return Mensaje.Portapapeles(estado, texto)
    }

    private fun consumir(cantidad: Int) {
        inicio += cantidad
        if (inicio == fin) {
            inicio = 0
            fin = 0
        }
    }

    private fun leerTeclas(b: ByteBuffer): Mensaje.Teclas {
        val modificadores = b.get().toInt() and 0xFF
        // Los códigos en 0 son espacios vacíos: no son teclas.
        val teclas = List(6) { b.get().toInt() and 0xFF }.filter { it != 0 }
        return Mensaje.Teclas(modificadores, teclas)
    }
}
