using Brinquito.Core.Logica;
using Brinquito.Core.Modelo;
using Brinquito.Core.Puertos;

namespace Brinquito.Core.Archivos;

/// <summary>
/// Decide cuándo aparece la tarjeta "Soltar aquí" (RF-A1.1, specs/hito4-archivos.md §2.3): con el botón izquierdo
/// presionado y el puntero quieto en el borde de salto durante <see cref="Espera"/>, una vez por cada vez que se
/// presiona el botón. El puntero no brinca mientras se arrastra (RF-A1.7, RF-3.3), así que no compite con el salto.
/// </summary>
/// <remarks>
/// Windows no avisa a otros programas cuando empieza un arrastre (ADR del hito 4): por eso se mira el botón y la
/// posición. Si lo que se arrastra no son archivos, la tarjeta lo dice y se esconde sola (la decide la ventana).
/// </remarks>
public sealed class VigiaDeArrastre
{
    /// <summary>Tiempo en el borde con el botón presionado antes de mostrar la tarjeta (como el prototipo, PA0.7).</summary>
    public static readonly TimeSpan Espera = TimeSpan.FromMilliseconds(300);

    private readonly EdgeDetector _borde;
    private readonly TimeProvider _tiempo;
    private long? _desde;
    private bool _mostrada;

    public VigiaDeArrastre(IDesktopLayout escritorio, TimeProvider tiempo, JumpEdge borde = JumpEdge.Right)
    {
        ArgumentNullException.ThrowIfNull(escritorio);
        ArgumentNullException.ThrowIfNull(tiempo);
        _borde = new EdgeDetector(escritorio, borde, tiempo);
        _tiempo = tiempo;
    }

    /// <summary>Borde de salto del equipo activo (RF-E3).</summary>
    public JumpEdge Borde
    {
        get => _borde.Borde;
        set => _borde.Borde = value;
    }

    /// <summary>
    /// Se llama seguido (cada 30 ms) con la posición del puntero y el botón izquierdo. Devuelve <c>true</c> una sola
    /// vez, cuando hay que mostrar la tarjeta.
    /// </summary>
    public bool Revisar(int x, int y, bool botonIzquierdo)
    {
        if (!botonIzquierdo)
        {
            _desde = null;
            _mostrada = false;
            return false;
        }

        if (_mostrada || !_borde.EnBorde(x, y))
        {
            _desde = null;
            return false;
        }

        var ahora = _tiempo.GetTimestamp();
        _desde ??= ahora;
        if (_tiempo.GetElapsedTime(_desde.Value, ahora) < Espera)
        {
            return false;
        }

        _mostrada = true;
        return true;
    }

    /// <summary>
    /// Dónde va la tarjeta: pegada al borde de salto del monitor donde está el puntero, centrada en el puntero y sin
    /// salirse del monitor, de modo que el puntero quede adentro.
    /// </summary>
    public static PixelRect Tarjeta(IReadOnlyList<PixelRect> monitores, JumpEdge borde, int x, int y, int ancho, int alto)
    {
        ArgumentNullException.ThrowIfNull(monitores);
        var m = monitores.FirstOrDefault(r => x >= r.Left && x < r.Right && y >= r.Top && y < r.Bottom);
        if (m == default)
        {
            m = monitores.Count > 0 ? monitores[0] : new PixelRect(0, 0, ancho, alto);
        }

        ancho = Math.Min(ancho, m.Width);
        alto = Math.Min(alto, m.Height);
        var izquierda = Math.Clamp(x - (ancho / 2), m.Left, m.Right - ancho);
        var arriba = Math.Clamp(y - (alto / 2), m.Top, m.Bottom - alto);
        (izquierda, arriba) = borde switch
        {
            JumpEdge.Right => (m.Right - ancho, arriba),
            JumpEdge.Left => (m.Left, arriba),
            JumpEdge.Top => (izquierda, m.Top),
            _ => (izquierda, m.Bottom - alto),
        };
        return new PixelRect(izquierda, arriba, izquierda + ancho, arriba + alto);
    }
}

/// <summary>Los textos de la tarjeta (RF-A1).</summary>
public static class TextosDeZona
{
    /// <summary>Cuando lo arrastrado no son archivos del disco (RF-A1.5).</summary>
    public const string NoSePuede = "Esto no se puede mandar todavía";

    /// <summary>Sin equipo conectado (RF-A1.6).</summary>
    public const string SinEquipo = "Conecta el celular para mandarle archivos";

    /// <summary>Con Brinquito en pausa (RF-A1.6).</summary>
    public const string EnPausa = "Brinquito está en pausa";

    /// <summary>Al aparecer, antes de saber qué se arrastra (RF-A1.1).</summary>
    public static string Invitacion(string? equipo) =>
        string.IsNullOrWhiteSpace(equipo) ? "Soltar aquí para mandar al celular" : $"Soltar aquí para mandar al {equipo}";

    /// <summary>Con archivos encima (RF-A1.2).</summary>
    public static string Acepta(int cantidad, bool hayCarpetas, string equipo)
    {
        var que = (cantidad, hayCarpetas) switch
        {
            (1, false) => "1 archivo",
            (1, true) => "1 carpeta",
            (_, false) => $"{cantidad} archivos",
            _ => $"{cantidad} elementos",
        };
        return $"Soltar para mandar {que} al {equipo}";
    }
}
