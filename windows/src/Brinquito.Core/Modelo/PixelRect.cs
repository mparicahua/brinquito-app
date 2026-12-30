namespace Brinquito.Core.Modelo;

/// <summary>
/// Rectángulo en píxeles de pantalla, con <see cref="Right"/> y <see cref="Bottom"/> exclusivos
/// (igual que el RECT de Windows). Sirve para el escritorio virtual y cada monitor (RF-2.2).
/// </summary>
public readonly record struct PixelRect(int Left, int Top, int Right, int Bottom)
{
    public int Width => Right - Left;

    public int Height => Bottom - Top;
}
