namespace Brinquito.Core.Puertos;

/// <summary>
/// Puerto de salida hacia el mouse de la PC. Lo implementa el adaptador de Windows con el gancho
/// <c>WH_MOUSE_LL</c> y una ventana de 1×1 sin cursor (ADR 0007).
/// </summary>
/// <remarks>
/// Regla de seguridad (RF-7): <see cref="Release"/> se puede llamar siempre, varias veces seguidas,
/// y nunca lanza excepciones. El núcleo lo llama primero al salir del Modo dispositivo.
/// </remarks>
public interface ILocalMouse
{
    /// <summary>Bloquea el mouse para Windows y oculta el puntero, que queda quieto (RF-3.4, RF-3.5).</summary>
    void Capture();

    /// <summary>Devuelve el mouse a Windows y muestra el puntero (RF-6, RF-7).</summary>
    void Release();

    /// <summary>Coloca el puntero de la PC, por ejemplo en el punto por donde salió (RF-6.2).</summary>
    void MoveCursorTo(int x, int y);
}
