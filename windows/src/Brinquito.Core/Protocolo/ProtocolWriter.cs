using System.Buffers.Binary;
using System.Text;

namespace Brinquito.Core.Protocolo;

/// <summary>Convierte mensajes en bytes (little-endian, tamaño fijo por tipo salvo <c>PORTAPAPELES</c>; design.md §6 y §12.4).</summary>
public static class ProtocolWriter
{
    /// <summary>
    /// Tamaño total de un mensaje de este tipo, o 0 si el tipo no existe. Para <c>PORTAPAPELES</c>, que es de largo
    /// variable, es el tamaño de la cabecera.
    /// </summary>
    public static int Tamano(byte tipo) => (TipoMensaje)tipo switch
    {
        TipoMensaje.Hola => 3,
        TipoMensaje.Listo => 6,
        TipoMensaje.Error => 2,
        TipoMensaje.Mover => 5,
        TipoMensaje.Botones => 2,
        TipoMensaje.Rueda => 2,
        TipoMensaje.Teclas => 8,
        TipoMensaje.Teclado => 2,
        TipoMensaje.Portapapeles => Portapapeles.Cabecera,
        TipoMensaje.PedirPortapapeles => 1,
        TipoMensaje.Latido => 9,
        TipoMensaje.Eco => 17,
        TipoMensaje.Chau => 1,
        _ => 0,
    };

    /// <summary>Los bytes de <paramref name="mensaje"/>.</summary>
    public static byte[] Escribir(Mensaje mensaje)
    {
        ArgumentNullException.ThrowIfNull(mensaje);
        if (mensaje is Portapapeles p)
        {
            return EscribirPortapapeles(p);
        }

        var bytes = new byte[Tamano((byte)mensaje.Tipo)];
        bytes[0] = (byte)mensaje.Tipo;
        var carga = bytes.AsSpan(1);
        switch (mensaje)
        {
            case Hola h:
                BinaryPrimitives.WriteUInt16LittleEndian(carga, h.Version);
                break;
            case Listo l:
                carga[0] = l.Android;
                BinaryPrimitives.WriteUInt16LittleEndian(carga[1..], l.Ancho);
                BinaryPrimitives.WriteUInt16LittleEndian(carga[3..], l.Alto);
                break;
            case ErrorAgente e:
                carga[0] = (byte)e.Codigo;
                break;
            case Mover m:
                BinaryPrimitives.WriteInt16LittleEndian(carga, m.Dx);
                BinaryPrimitives.WriteInt16LittleEndian(carga[2..], m.Dy);
                break;
            case Botones b:
                carga[0] = (byte)b.Mascara;
                break;
            case Rueda r:
                carga[0] = unchecked((byte)r.Pasos);
                break;
            case Teclas k:
                carga[0] = k.Modificadores;
                carga[1] = k.T1;
                carga[2] = k.T2;
                carga[3] = k.T3;
                carga[4] = k.T4;
                carga[5] = k.T5;
                carga[6] = k.T6;
                break;
            case Teclado t:
                carga[0] = t.Crear ? (byte)1 : (byte)0;
                break;
            case Latido t:
                BinaryPrimitives.WriteUInt64LittleEndian(carga, t.Marca);
                break;
            case Eco eco:
                BinaryPrimitives.WriteUInt64LittleEndian(carga, eco.Marca);
                BinaryPrimitives.WriteUInt64LittleEndian(carga[8..], eco.Escrito);
                break;
            case Chau or PedirPortapapeles:
                break;
            default:
                throw new ArgumentException($"Mensaje sin formato: {mensaje.GetType().Name}", nameof(mensaje));
        }

        return bytes;
    }

    private static byte[] EscribirPortapapeles(Portapapeles p)
    {
        var largo = Encoding.UTF8.GetByteCount(p.Texto);
        if (largo > Portapapeles.MaximoBytes)
        {
            throw new ArgumentException($"El texto del portapapeles pasa de {Portapapeles.MaximoBytes} bytes.", nameof(p));
        }

        var bytes = new byte[Portapapeles.Cabecera + largo];
        bytes[0] = (byte)TipoMensaje.Portapapeles;
        bytes[1] = (byte)p.Estado;
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(2), (uint)largo);
        Encoding.UTF8.GetBytes(p.Texto, bytes.AsSpan(Portapapeles.Cabecera));
        return bytes;
    }
}
