namespace Brinquito.Core.Modelo;

/// <summary>
/// Un movimiento crudo del mouse (sin la aceleración de Windows) y dónde estaba el puntero de la PC
/// en ese momento. Lo produce el adaptador de Windows con Raw Input (ADR 0007).
/// </summary>
/// <param name="Dx">Movimiento horizontal en conteos del mouse.</param>
/// <param name="Dy">Movimiento vertical en conteos del mouse (positivo hacia abajo).</param>
/// <param name="CursorX">Posición X del puntero de la PC.</param>
/// <param name="CursorY">Posición Y del puntero de la PC.</param>
/// <param name="Timestamp">Marca de tiempo de <see cref="TimeProvider.GetTimestamp"/>.</param>
public readonly record struct MouseMove(int Dx, int Dy, int CursorX, int CursorY, long Timestamp);
