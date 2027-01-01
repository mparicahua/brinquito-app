using System.Globalization;

namespace Brinquito.Core.Localhost;

/// <summary>Un reenvío inverso tal como lo lista ADB: el lado del equipo y el lado de la PC (por ejemplo, <c>tcp:5500</c>).</summary>
public sealed record ReenvioInverso(string EnEquipo, string EnPc);

/// <summary>Un puerto en un equipo.</summary>
public sealed record PuertoEnEquipo(string Serial, int Puerto);

/// <summary>Un puerto de la lista que en el equipo ya apunta a otro lado (otra herramienta).</summary>
public sealed record ConflictoDePuerto(PuertoEnEquipo Donde, string Destino);

/// <summary>Lo que hay que hacer para que los equipos tengan los puertos compartidos (specs/hito-equipos.md §2.3).</summary>
/// <param name="Crear">Reenvíos que faltan.</param>
/// <param name="Quitar">Reenvíos propios que ya no se comparten.</param>
/// <param name="Adoptar">Reenvíos iguales hechos a mano: se toman como propios y no se duplican (RF-E4.5).</param>
/// <param name="Conflictos">Puertos que usa otra herramienta: no se tocan (RF-E4.5).</param>
public sealed record PlanDePuertos(
    IReadOnlyList<PuertoEnEquipo> Crear,
    IReadOnlyList<PuertoEnEquipo> Quitar,
    IReadOnlyList<PuertoEnEquipo> Adoptar,
    IReadOnlyList<ConflictoDePuerto> Conflictos);

/// <summary>Compara los puertos que se quieren compartir con los reenvíos que hay en cada equipo (RF-E4, ADR 0016).</summary>
public static class PuertosCompartidos
{
    /// <summary>El mensaje cuando el número no sirve.</summary>
    public const string PuertoInvalido = "Escribe un número de puerto entre 1 y 65535.";

    /// <param name="compartidos">Los puertos marcados como compartidos.</param>
    /// <param name="existentes">Los equipos destino y lo que ADB listó en cada uno (pregunta 1: todos los conectados).</param>
    /// <param name="propios">Los reenvíos que creó o adoptó Brinquito: los únicos que puede quitar (RF-E4.6).</param>
    public static PlanDePuertos Comparar(
        IReadOnlyCollection<int> compartidos,
        IReadOnlyDictionary<string, IReadOnlyList<ReenvioInverso>> existentes,
        IReadOnlyCollection<PuertoEnEquipo> propios)
    {
        ArgumentNullException.ThrowIfNull(compartidos);
        ArgumentNullException.ThrowIfNull(existentes);
        ArgumentNullException.ThrowIfNull(propios);

        var crear = new List<PuertoEnEquipo>();
        var quitar = new List<PuertoEnEquipo>();
        var adoptar = new List<PuertoEnEquipo>();
        var conflictos = new List<ConflictoDePuerto>();
        var suyos = propios.ToHashSet();

        foreach (var (serial, hay) in existentes)
        {
            foreach (var puerto in compartidos)
            {
                var donde = new PuertoEnEquipo(serial, puerto);
                var actual = hay.FirstOrDefault(r => Puerto(r.EnEquipo) == puerto);
                if (actual is null)
                {
                    crear.Add(donde);
                }
                else if (Puerto(actual.EnPc) != puerto)
                {
                    conflictos.Add(new ConflictoDePuerto(donde, actual.EnPc.Trim()));
                }
                else if (!suyos.Contains(donde))
                {
                    adoptar.Add(donde);
                }
            }

            foreach (var propio in suyos.Where(p => p.Serial == serial && !compartidos.Contains(p.Puerto)))
            {
                if (hay.Any(r => Puerto(r.EnEquipo) == propio.Puerto && Puerto(r.EnPc) == propio.Puerto))
                {
                    quitar.Add(propio);
                }
            }
        }

        return new PlanDePuertos(crear, quitar, adoptar, conflictos);
    }

    /// <summary>Valida lo que escribe el usuario en "Agregar puerto…". Devuelve el error, o <c>null</c> si sirve.</summary>
    public static string? Validar(string? texto, out int puerto)
    {
        if (int.TryParse(texto?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out puerto) && puerto is >= 1 and <= 65535)
        {
            return null;
        }

        puerto = 0;
        return PuertoInvalido;
    }

    /// <summary>El número de <c>tcp:P</c>, o -1 si es otra cosa (<c>localabstract:…</c>).</summary>
    internal static int Puerto(string especificacion)
    {
        var e = especificacion.Trim();
        return e.StartsWith("tcp:", StringComparison.OrdinalIgnoreCase)
            && int.TryParse(e.AsSpan(4), NumberStyles.None, CultureInfo.InvariantCulture, out var p)
            ? p
            : -1;
    }
}
