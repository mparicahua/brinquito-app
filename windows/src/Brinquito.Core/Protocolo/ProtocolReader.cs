using System.Buffers.Binary;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using Brinquito.Core.Modelo;

namespace Brinquito.Core.Protocolo;

/// <summary>
/// Arma mensajes con los bytes que llegan del canal. TCP puede partir un mensaje o pegar varios: este lector
/// junta los trozos con <see cref="Agregar"/> y entrega mensajes completos con <see cref="TryLeer"/>.
/// </summary>
public sealed class ProtocolReader
{
    private byte[] _buffer = new byte[256];
    private int _inicio;
    private int _fin;

    /// <summary>Añade bytes recibidos.</summary>
    public void Agregar(ReadOnlySpan<byte> datos)
    {
        if (_fin + datos.Length > _buffer.Length)
        {
            var pendientes = _fin - _inicio;
            if (pendientes + datos.Length > _buffer.Length)
            {
                Array.Resize(ref _buffer, Math.Max(_buffer.Length * 2, pendientes + datos.Length));
            }

            Array.Copy(_buffer, _inicio, _buffer, 0, pendientes);
            _inicio = 0;
            _fin = pendientes;
        }

        datos.CopyTo(_buffer.AsSpan(_fin));
        _fin += datos.Length;
    }

    /// <summary>Saca el siguiente mensaje completo, si lo hay.</summary>
    /// <exception cref="ProtocolException">El siguiente byte de tipo no existe en el protocolo, o un texto pasa del máximo.</exception>
    public bool TryLeer([NotNullWhen(true)] out Mensaje? mensaje)
    {
        mensaje = null;
        if (_fin == _inicio)
        {
            return false;
        }

        var tipo = _buffer[_inicio];
        var tamano = ProtocolWriter.Tamano(tipo);
        if (tamano == 0)
        {
            throw new ProtocolException($"Tipo de mensaje desconocido: 0x{tipo:X2}");
        }

        if (_fin - _inicio < tamano)
        {
            return false;
        }

        if (tipo == (byte)TipoMensaje.Portapapeles)
        {
            // Largo variable (ADR 0014): la cabecera dice cuánto texto sigue.
            var largo = BinaryPrimitives.ReadUInt32LittleEndian(_buffer.AsSpan(_inicio + 2));
            if (largo > Portapapeles.MaximoBytes)
            {
                throw new ProtocolException($"Texto del portapapeles demasiado largo: {largo} bytes");
            }

            tamano += (int)largo;
            if (_fin - _inicio < tamano)
            {
                return false;
            }
        }

        mensaje = Leer(_buffer.AsSpan(_inicio, tamano));
        _inicio += tamano;
        if (_inicio == _fin)
        {
            _inicio = _fin = 0;
        }

        return true;
    }

    private static Mensaje Leer(ReadOnlySpan<byte> m)
    {
        var c = m[1..];
        return (TipoMensaje)m[0] switch
        {
            TipoMensaje.Hola => new Hola(BinaryPrimitives.ReadUInt16LittleEndian(c)),
            TipoMensaje.Listo => new Listo(c[0], BinaryPrimitives.ReadUInt16LittleEndian(c[1..]), BinaryPrimitives.ReadUInt16LittleEndian(c[3..])),
            TipoMensaje.Error => new ErrorAgente((CodigoError)c[0]),
            TipoMensaje.Mover => new Mover(BinaryPrimitives.ReadInt16LittleEndian(c), BinaryPrimitives.ReadInt16LittleEndian(c[2..])),
            TipoMensaje.Botones => new Botones((MouseButtons)c[0]),
            TipoMensaje.Rueda => new Rueda(unchecked((sbyte)c[0])),
            TipoMensaje.Teclas => Teclas.Desde(c[0], [.. c[1..7].ToArray().Where(t => t != 0)]),
            TipoMensaje.Teclado => new Teclado(c[0] != 0),
            TipoMensaje.Portapapeles => new Portapapeles((EstadoPortapapeles)c[0], Encoding.UTF8.GetString(m[Portapapeles.Cabecera..])),
            TipoMensaje.PedirPortapapeles => PedirPortapapeles.Instancia,
            TipoMensaje.Latido => new Latido(BinaryPrimitives.ReadUInt64LittleEndian(c)),
            TipoMensaje.Eco => new Eco(BinaryPrimitives.ReadUInt64LittleEndian(c), BinaryPrimitives.ReadUInt64LittleEndian(c[8..])),
            _ => Chau.Instancia,
        };
    }
}
