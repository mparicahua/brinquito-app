using System.Globalization;
using System.Text.Json;
using Brinquito.Core.Modelo;
using Brinquito.Core.Protocolo;
using Brinquito.Testing;

namespace Brinquito.Core.Tests.Protocolo;

/// <summary>Lee protocolo/vectores.json, el archivo que comparten las pruebas de C# y de Kotlin (T1.1).</summary>
internal static class Vectores
{
    private static readonly JsonDocument Documento =
        JsonDocument.Parse(File.ReadAllText(RepoRoot.Combine("protocolo", "vectores.json")));

    public static int VersionProtocolo => Documento.RootElement.GetProperty("versionProtocolo").GetInt32();

    public static TheoryData<string> Nombres() => [.. Lista("vectores")];

    public static TheoryData<string> NombresInvalidos() => [.. Lista("invalidos")];

    public static (Mensaje Mensaje, byte[] Bytes) Vector(string nombre)
    {
        var v = Buscar("vectores", nombre);
        return (Construir(v.GetProperty("tipo").GetString()!, v.GetProperty("campos")), Hex(v.GetProperty("bytes").GetString()!));
    }

    public static byte[] BytesInvalidos(string nombre) => Hex(Buscar("invalidos", nombre).GetProperty("bytes").GetString()!);

    /// <summary>Todos los vectores válidos pegados, en orden.</summary>
    public static (List<Mensaje> Mensajes, byte[] Bytes) Todos()
    {
        var mensajes = new List<Mensaje>();
        var bytes = new List<byte>();
        foreach (var nombre in Lista("vectores"))
        {
            var (m, b) = Vector(nombre);
            mensajes.Add(m);
            bytes.AddRange(b);
        }

        return (mensajes, [.. bytes]);
    }

    private static List<string> Lista(string lista) =>
        [.. Documento.RootElement.GetProperty(lista).EnumerateArray().Select(v => v.GetProperty("nombre").GetString()!)];

    private static JsonElement Buscar(string lista, string nombre) =>
        Documento.RootElement.GetProperty(lista).EnumerateArray().First(v => v.GetProperty("nombre").GetString() == nombre);

    private static byte[] Hex(string texto) =>
        [.. texto.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(h => byte.Parse(h, NumberStyles.HexNumber, CultureInfo.InvariantCulture))];

    private static Mensaje Construir(string tipo, JsonElement c) => tipo switch
    {
        "HOLA" => new Hola(c.GetProperty("version").GetUInt16()),
        "LISTO" => new Listo(c.GetProperty("android").GetByte(), c.GetProperty("ancho").GetUInt16(), c.GetProperty("alto").GetUInt16()),
        "ERROR" => new ErrorAgente((CodigoError)c.GetProperty("codigo").GetByte()),
        "MOVER" => new Mover(c.GetProperty("dx").GetInt16(), c.GetProperty("dy").GetInt16()),
        "BOTONES" => new Botones((MouseButtons)c.GetProperty("mascara").GetByte()),
        "RUEDA" => new Rueda(c.GetProperty("pasos").GetSByte()),
        "TECLAS" => Teclas.Desde(c.GetProperty("modificadores").GetByte(), [.. c.GetProperty("teclas").EnumerateArray().Select(t => t.GetByte())]),
        "TECLADO" => new Teclado(c.GetProperty("crear").GetBoolean()),
        "PORTAPAPELES" => new Portapapeles((EstadoPortapapeles)c.GetProperty("estado").GetByte(), c.GetProperty("texto").GetString()!),
        "PEDIR_PORTAPAPELES" => PedirPortapapeles.Instancia,
        "LATIDO" => new Latido(c.GetProperty("marca").GetUInt64()),
        "ECO" => new Eco(c.GetProperty("marca").GetUInt64(), c.GetProperty("escrito").GetUInt64()),
        "CHAU" => Chau.Instancia,
        _ => throw new InvalidOperationException("Tipo desconocido en vectores.json: " + tipo),
    };
}
