using Brinquito.Core.Modelo;

namespace Brinquito.Core.Equipos;

/// <summary>Una línea del submenú Equipos.</summary>
/// <param name="Serial">La serie para cambiar de equipo, o <c>null</c> en la línea "Ningún equipo conectado".</param>
public sealed record LineaDeEquipo(string? Serial, string Texto, bool Habilitada, bool Marcada);

/// <summary>Textos del submenú Equipos y de la línea de estado (RF-E1).</summary>
public static class MenuDeEquipos
{
    /// <summary>Una línea por equipo visible, con check en el activo (RF-E1.2 a RF-E1.6).</summary>
    public static IReadOnlyList<LineaDeEquipo> Lineas(IReadOnlyList<DeviceInfo> visibles, string? serialActivo)
    {
        ArgumentNullException.ThrowIfNull(visibles);
        if (visibles.Count == 0)
        {
            return [new LineaDeEquipo(null, "Ningún equipo conectado", false, false)];
        }

        return [.. visibles.Select(d => Linea(d, serialActivo))];
    }

    /// <summary>" (y N equipos más)" para la línea de estado, o vacío si no hay otros (RF-E1.7).</summary>
    public static string Otros(IReadOnlyList<DeviceInfo> lista, string? serialActivo)
    {
        ArgumentNullException.ThrowIfNull(lista);
        var otros = lista.Count(d => d.State != DeviceState.Offline && d.Serial != serialActivo);
        return otros switch
        {
            0 => string.Empty,
            1 => " (y 1 equipo más)",
            _ => $" (y {otros} equipos más)",
        };
    }

    private static LineaDeEquipo Linea(DeviceInfo d, string? serialActivo)
    {
        if (d.State == DeviceState.Unauthorized)
        {
            return new(d.Serial, $"{d.Nombre} · acepta el aviso de depuración USB", false, false);
        }

        if (!EquipoElegido.Compatible(d))
        {
            return new(d.Serial, $"{d.Nombre} · necesita Android {Requisitos.AndroidMinimo}", false, false);
        }

        var texto = d.AndroidVersion is { } v ? $"{d.Nombre} · Android {v}" : d.Nombre;
        return new(d.Serial, texto, true, d.Serial == serialActivo);
    }
}
