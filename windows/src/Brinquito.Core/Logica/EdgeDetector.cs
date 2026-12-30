using Brinquito.Core.Modelo;
using Brinquito.Core.Puertos;

namespace Brinquito.Core.Logica;

/// <summary>
/// Decide cuándo el puntero brinca al dispositivo (RF-2, RF-3.1 a RF-3.3, design.md §4.3): acumula el empuje
/// hacia afuera mientras el puntero está en el último píxel del borde de salto.
/// </summary>
/// <remarks>
/// El borde cuenta solo en los tramos donde no hay otro monitor más allá (RF-2.2). Un movimiento hacia adentro,
/// una pausa de más de 300 ms o un botón presionado reinician el empuje.
/// </remarks>
public sealed class EdgeDetector
{
    /// <summary>Empuje mínimo por defecto, en conteos del mouse (RF-3.1).</summary>
    public const int DistanciaPorDefecto = 30;

    /// <summary>Una pausa más larga que esto reinicia el empuje (design.md §4.3).</summary>
    public static readonly TimeSpan PausaMaxima = TimeSpan.FromMilliseconds(300);

    private readonly IDesktopLayout _escritorio;
    private readonly TimeProvider _tiempo;
    private readonly int _distanciaMinima;
    private JumpEdge _borde;
    private long _ultimoEmpuje;

    public EdgeDetector(IDesktopLayout escritorio, JumpEdge borde, TimeProvider tiempo, int distanciaMinima = DistanciaPorDefecto)
    {
        ArgumentNullException.ThrowIfNull(escritorio);
        ArgumentNullException.ThrowIfNull(tiempo);
        ArgumentOutOfRangeException.ThrowIfLessThan(distanciaMinima, 1);
        _escritorio = escritorio;
        _borde = borde;
        _tiempo = tiempo;
        _distanciaMinima = distanciaMinima;
    }

    /// <summary>Borde de salto (RF-2.1). Cambiarlo reinicia el empuje.</summary>
    public JumpEdge Borde
    {
        get => _borde;
        set
        {
            _borde = value;
            Reiniciar();
        }
    }

    /// <summary>Empuje acumulado hasta ahora.</summary>
    public int Empuje { get; private set; }

    /// <summary>Botones presionados en la PC: con alguno presionado no se salta (RF-3.3).</summary>
    public MouseButtons Botones { get; set; }

    /// <summary>Procesa un movimiento. Devuelve <c>true</c> si hay que saltar al dispositivo.</summary>
    public bool Mover(MouseMove movimiento)
    {
        var haciaAfuera = _borde switch
        {
            JumpEdge.Right => movimiento.Dx,
            JumpEdge.Left => -movimiento.Dx,
            JumpEdge.Top => -movimiento.Dy,
            _ => movimiento.Dy,
        };

        if (Botones != MouseButtons.None || haciaAfuera < 0 || !EnBorde(movimiento.CursorX, movimiento.CursorY))
        {
            Reiniciar();
            return false;
        }

        if (haciaAfuera == 0)
        {
            return false;
        }

        if (Empuje > 0 && _tiempo.GetElapsedTime(_ultimoEmpuje, movimiento.Timestamp) > PausaMaxima)
        {
            Empuje = 0;
        }

        Empuje += haciaAfuera;
        _ultimoEmpuje = movimiento.Timestamp;
        if (Empuje < _distanciaMinima)
        {
            return false;
        }

        Reiniciar();
        return true;
    }

    /// <summary>Pone el empuje en cero.</summary>
    public void Reiniciar() => Empuje = 0;

    /// <summary>¿El punto está en el último píxel del borde de salto, sin otro monitor más allá?</summary>
    public bool EnBorde(int x, int y)
    {
        var monitores = _escritorio.Monitors;
        var actual = monitores.FirstOrDefault(m => x >= m.Left && x < m.Right && y >= m.Top && y < m.Bottom);
        if (actual == default)
        {
            return false;
        }

        return _borde switch
        {
            JumpEdge.Right => x == actual.Right - 1 && !monitores.Any(n => n.Left >= actual.Right && y >= n.Top && y < n.Bottom),
            JumpEdge.Left => x == actual.Left && !monitores.Any(n => n.Right <= actual.Left && y >= n.Top && y < n.Bottom),
            JumpEdge.Top => y == actual.Top && !monitores.Any(n => n.Bottom <= actual.Top && x >= n.Left && x < n.Right),
            _ => y == actual.Bottom - 1 && !monitores.Any(n => n.Top >= actual.Bottom && x >= n.Left && x < n.Right),
        };
    }
}
