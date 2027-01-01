using Brinquito.Core.Modelo;

namespace Brinquito.Core.Equipos;

/// <summary>Resultado de <see cref="EquipoElegido.Elegir"/>.</summary>
/// <param name="Equipo">El equipo que se usa.</param>
/// <param name="Sustituto">Había un equipo recordado, no está, y se usa otro (pregunta 2 de §1.8).</param>
/// <param name="HayOtros">Hay más equipos que se podrían usar.</param>
public sealed record Eleccion(DeviceInfo Equipo, bool Sustituto, bool HayOtros);

/// <summary>
/// Qué equipo usa Brinquito cuando no hay sesión (RF-E2, specs/hito-equipos.md §2.2). Cuando hay sesión no se llama:
/// así, si vuelve el equipo recordado, no le quita el mouse al que se está usando (decidido por Mharco, 2027-01-01).
/// </summary>
public static class EquipoElegido
{
    /// <summary>Autorizado y con Android suficiente (o todavía sin versión conocida).</summary>
    public static bool Compatible(DeviceInfo equipo)
    {
        ArgumentNullException.ThrowIfNull(equipo);
        return equipo.State == DeviceState.Ready && equipo.AndroidVersion is null or >= Requisitos.AndroidMinimo;
    }

    /// <summary>La lista sin las entradas offline, como <c>127.0.0.1:5037 offline</c> (RF-E1.5).</summary>
    public static IReadOnlyList<DeviceInfo> Visibles(IReadOnlyList<DeviceInfo> lista)
    {
        ArgumentNullException.ThrowIfNull(lista);
        return [.. lista.Where(d => d.State != DeviceState.Offline)];
    }

    /// <summary>
    /// El recordado si está y es compatible; si no, el primero compatible en el orden de ADB (el que se conectó
    /// primero); si no hay ninguno, <c>null</c>.
    /// </summary>
    public static Eleccion? Elegir(IReadOnlyList<DeviceInfo> lista, string? recordado)
    {
        ArgumentNullException.ThrowIfNull(lista);
        var compatibles = lista.Where(Compatible).ToList();
        if (compatibles.Count == 0)
        {
            return null;
        }

        var elegido = compatibles.Find(d => d.Serial == recordado);
        return elegido is not null
            ? new Eleccion(elegido, false, compatibles.Count > 1)
            : new Eleccion(compatibles[0], recordado is not null, compatibles.Count > 1);
    }
}
