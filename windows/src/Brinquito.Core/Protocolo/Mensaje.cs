using Brinquito.Core.Modelo;

namespace Brinquito.Core.Protocolo;

/// <summary>Tipo de mensaje: el primer byte de cada mensaje del protocolo (design.md §6).</summary>
public enum TipoMensaje : byte
{
    Hola = 0x01,
    Listo = 0x02,
    Error = 0x03,
    Mover = 0x10,
    Botones = 0x11,
    Rueda = 0x12,
    Latido = 0x20,
    Eco = 0x21,
    Chau = 0x7F,
}

/// <summary>Por qué el agente rechazó la conexión. Los mismos códigos usa el agente en Kotlin.</summary>
public enum CodigoError : byte
{
    /// <summary>La versión del protocolo de la PC no es la del agente.</summary>
    VersionDistinta = 1,

    /// <summary>Llegó un tipo de mensaje que no existe.</summary>
    MensajeDesconocido = 2,

    /// <summary>Llegó un mensaje antes de <c>HOLA</c>.</summary>
    SinSaludo = 3,

    /// <summary>El agente no pudo crear el mouse virtual en <c>/dev/uhid</c>.</summary>
    SinMouseVirtual = 4,
}

/// <summary>Un mensaje del protocolo entre la PC y el agente (design.md §6).</summary>
public abstract record Mensaje
{
    public abstract TipoMensaje Tipo { get; }
}

/// <summary>PC → agente: saludo con la versión del protocolo.</summary>
public sealed record Hola(ushort Version) : Mensaje
{
    public override TipoMensaje Tipo => TipoMensaje.Hola;
}

/// <summary>Agente → PC: el mouse virtual está creado. El tamaño de pantalla es 0 si el agente no lo conoce.</summary>
public sealed record Listo(byte Android, ushort Ancho, ushort Alto) : Mensaje
{
    public override TipoMensaje Tipo => TipoMensaje.Listo;
}

/// <summary>Agente → PC: error; el agente cierra la conexión después de mandarlo.</summary>
public sealed record ErrorAgente(CodigoError Codigo) : Mensaje
{
    public override TipoMensaje Tipo => TipoMensaje.Error;
}

/// <summary>PC → agente: movimiento relativo, ya multiplicado por la velocidad (RF-4).</summary>
public sealed record Mover(short Dx, short Dy) : Mensaje
{
    public override TipoMensaje Tipo => TipoMensaje.Mover;
}

/// <summary>PC → agente: estado completo de los botones (RF-5).</summary>
public sealed record Botones(MouseButtons Mascara) : Mensaje
{
    public override TipoMensaje Tipo => TipoMensaje.Botones;
}

/// <summary>PC → agente: pasos de rueda vertical, positivo hacia arriba (RF-5.3).</summary>
public sealed record Rueda(sbyte Pasos) : Mensaje
{
    public override TipoMensaje Tipo => TipoMensaje.Rueda;
}

/// <summary>Ambos sentidos: latido con la marca de tiempo de la PC en µs (RNF-3).</summary>
public sealed record Latido(ulong Marca) : Mensaje
{
    public override TipoMensaje Tipo => TipoMensaje.Latido;
}

/// <summary>Agente → PC: respuesta al latido, con la marca recibida y la hora del agente en µs.</summary>
public sealed record Eco(ulong Marca, ulong Escrito) : Mensaje
{
    public override TipoMensaje Tipo => TipoMensaje.Eco;
}

/// <summary>PC → agente: fin de la conexión; el agente quita el mouse virtual.</summary>
public sealed record Chau : Mensaje
{
    public static Chau Instancia { get; } = new();

    public override TipoMensaje Tipo => TipoMensaje.Chau;
}
