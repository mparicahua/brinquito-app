namespace Brinquito.Core.Modelo;

/// <summary>
/// Borde de la pantalla de la PC por donde el puntero brinca al dispositivo (RF-2).
/// El valor por defecto es <see cref="Right"/>, como pide RF-2.1.
/// </summary>
public enum JumpEdge
{
    Right = 0,
    Left = 1,
    Top = 2,
    Bottom = 3,
}
