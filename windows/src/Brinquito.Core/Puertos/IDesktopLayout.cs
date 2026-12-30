using Brinquito.Core.Modelo;

namespace Brinquito.Core.Puertos;

/// <summary>
/// Cómo están los monitores de la PC, para saber dónde está el borde de salto (RF-2.2).
/// Lo implementa el adaptador de Windows.
/// </summary>
public interface IDesktopLayout
{
    /// <summary>Rectángulo de cada monitor, en coordenadas del escritorio virtual.</summary>
    IReadOnlyList<PixelRect> Monitors { get; }
}
