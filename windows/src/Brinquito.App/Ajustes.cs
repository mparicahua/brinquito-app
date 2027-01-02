using System.Text.Json;
using System.Text.Json.Serialization;
using Brinquito.Core.Modelo;

namespace Brinquito.App;

/// <summary>Ajustes del usuario en <c>%APPDATA%\Brinquito\ajustes.json</c> (RF-2.3, RF-4.3, T6.1).</summary>
internal sealed class Ajustes
{
    private static readonly JsonSerializerOptions Opciones = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static string Carpeta { get; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Brinquito");

    private static string Archivo => Path.Combine(Carpeta, "ajustes.json");

    /// <summary>Borde de un equipo nuevo (RF-E3.2). Antes del hito E era el único borde.</summary>
    public JumpEdge Borde { get; set; } = JumpEdge.Right;

    /// <summary>Borde de salto de cada equipo, por serie (RF-E3, RF-2.3).</summary>
    public Dictionary<string, JumpEdge> BordePorEquipo { get; set; } = [];

    /// <summary>Serie del último equipo elegido a mano en Equipos (RF-E2.3).</summary>
    public string? EquipoRecordado { get; set; }

    /// <summary>Nombre de ese equipo, para decir que no está conectado (RF-E2.5).</summary>
    public string? NombreDelRecordado { get; set; }

    /// <summary>Puertos de Compartir localhost y si están compartidos (RF-E4.9).</summary>
    public List<PuertoGuardado> Puertos { get; set; } = [];

    public double Velocidad { get; set; } = 1;

    /// <summary>Compartir el portapapeles con el celular (RF-16.4). Activado por defecto.</summary>
    public bool CompartirPortapapeles { get; set; } = true;

    /// <summary>Ruta de adb.exe o de su carpeta, si el usuario la eligió (RF-1.1).</summary>
    public string? RutaAdb { get; set; }

    public static Ajustes Cargar()
    {
        try
        {
            return File.Exists(Archivo)
                ? JsonSerializer.Deserialize<Ajustes>(File.ReadAllText(Archivo), Opciones) ?? new Ajustes()
                : new Ajustes();
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException)
        {
            return new Ajustes();
        }
    }

    public void Guardar()
    {
        try
        {
            Directory.CreateDirectory(Carpeta);
            File.WriteAllText(Archivo, JsonSerializer.Serialize(this, Opciones));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Registro.Escribir("No pude guardar los ajustes: " + e.Message);
        }
    }
}

/// <summary>Un puerto de Compartir localhost (RF-E4.1).</summary>
internal sealed class PuertoGuardado
{
    public int Numero { get; set; }

    public bool Compartido { get; set; } = true;
}
