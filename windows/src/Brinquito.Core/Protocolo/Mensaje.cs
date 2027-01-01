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
    Teclas = 0x13,
    Teclado = 0x14,
    Portapapeles = 0x30,
    PedirPortapapeles = 0x31,
    Latido = 0x20,
    Eco = 0x21,
    Chau = 0x7F,
}

/// <summary>Qué trae un mensaje <c>PORTAPAPELES</c> (design.md §12.4). Los mismos valores usa el agente en Kotlin.</summary>
public enum EstadoPortapapeles : byte
{
    /// <summary>Trae texto. Es el único estado que manda la PC.</summary>
    Texto = 0,

    /// <summary>El portapapeles del celular no cambió desde la última vez.</summary>
    SinCambios = 1,

    /// <summary>Lo copiado en el celular no es texto (por ejemplo, una imagen).</summary>
    SinTexto = 2,

    /// <summary>Android lo marcó como sensible (RF-16.2).</summary>
    Sensible = 3,

    /// <summary>Pasa de 256 KiB (RF-15.3).</summary>
    MuyGrande = 4,

    /// <summary>El agente no pudo leerlo (RF-17.1).</summary>
    NoSePudo = 5,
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

/// <summary>
/// PC → agente (hito 2): estado completo del teclado (design.md §11): modificadores en bits (bit 0 <c>Ctrl</c>
/// izquierdo … bit 7 <c>Win</c> derecho) y hasta 6 teclas presionadas, con su código HID de la página 0x07.
/// Un 0 es un espacio vacío.
/// </summary>
public sealed record Teclas(byte Modificadores, byte T1 = 0, byte T2 = 0, byte T3 = 0, byte T4 = 0, byte T5 = 0, byte T6 = 0) : Mensaje
{
    /// <summary>Máximo de teclas comunes en un mensaje.</summary>
    public const int Maximo = 6;

    /// <summary>Ninguna tecla presionada: se manda al salir del Modo dispositivo (RF-12.2).</summary>
    public static Teclas Vacio { get; } = new(0);

    public override TipoMensaje Tipo => TipoMensaje.Teclas;

    /// <summary>Las teclas comunes presionadas, sin los espacios vacíos.</summary>
    public IReadOnlyList<byte> Lista => new[] { T1, T2, T3, T4, T5, T6 }.Where(t => t != 0).ToArray();

    /// <summary>Arma el mensaje con las primeras <see cref="Maximo"/> teclas de <paramref name="teclas"/>.</summary>
    public static Teclas Desde(byte modificadores, IReadOnlyList<byte> teclas)
    {
        ArgumentNullException.ThrowIfNull(teclas);
        byte En(int i) => i < teclas.Count ? teclas[i] : (byte)0;
        return new Teclas(modificadores, En(0), En(1), En(2), En(3), En(4), En(5));
    }
}

/// <summary>PC → agente (hito 2): crear (<c>true</c>) o quitar (<c>false</c>) "Brinquito Teclado" (RF-13).</summary>
public sealed record Teclado(bool Crear) : Mensaje
{
    public override TipoMensaje Tipo => TipoMensaje.Teclado;
}

/// <summary>
/// Ambos sentidos (hito 3): el texto del portapapeles, o por qué no viene (design.md §12.4). Es el único mensaje de
/// largo variable (ADR 0014). Si <see cref="Estado"/> no es <see cref="EstadoPortapapeles.Texto"/>, el texto va vacío.
/// </summary>
public sealed record Portapapeles(EstadoPortapapeles Estado, string Texto) : Mensaje
{
    /// <summary>Cabecera: tipo, estado (u8) y largo del texto en bytes (u32).</summary>
    public const int Cabecera = 6;

    /// <summary>Largo máximo del texto en bytes UTF-8 (RF-15.3).</summary>
    public const int MaximoBytes = 262_144;

    public override TipoMensaje Tipo => TipoMensaje.Portapapeles;

    /// <summary>Un mensaje con texto.</summary>
    public static Portapapeles ConTexto(string texto) => new(EstadoPortapapeles.Texto, texto);

    /// <summary>Un mensaje sin texto, con el motivo.</summary>
    public static Portapapeles Sin(EstadoPortapapeles estado) => new(estado, string.Empty);
}

/// <summary>PC → agente (hito 3): pide el portapapeles del celular; el agente contesta un <see cref="Portapapeles"/>.</summary>
public sealed record PedirPortapapeles : Mensaje
{
    public static PedirPortapapeles Instancia { get; } = new();

    public override TipoMensaje Tipo => TipoMensaje.PedirPortapapeles;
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
