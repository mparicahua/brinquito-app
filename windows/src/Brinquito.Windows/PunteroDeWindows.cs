namespace Brinquito.Windows;

/// <summary>
/// Lo que la tarjeta "Soltar aquí" necesita saber del puntero (hito 4, RF-A1.1): dónde está y si el botón
/// principal está presionado, y cómo provocar un movimiento sin moverlo.
/// </summary>
public static class PunteroDeWindows
{
    /// <summary>Posición del puntero en píxeles de pantalla.</summary>
    public static (int X, int Y) Posicion() => Win32.GetCursorPos(out var p) ? (p.X, p.Y) : (int.MinValue, int.MinValue);

    /// <summary>¿Está presionado el botón principal? (con los botones cambiados para zurdos, es el derecho físico).</summary>
    public static bool BotonPrincipalPresionado()
    {
        var tecla = Win32.GetSystemMetrics(Win32.SM_SWAPBUTTON) != 0 ? Win32.VK_RBUTTON : Win32.VK_LBUTTON;
        return (Win32.GetAsyncKeyState(tecla) & 0x8000) != 0;
    }

    /// <summary>
    /// Vuelve a poner el puntero donde está. Genera un movimiento, y con eso el arrastre de Windows revisa qué ventana
    /// tiene debajo y le avisa a la tarjeta que acaba de aparecer (specs/hito4-archivos.md §2.3, PA0.7).
    /// </summary>
    public static void Reponer(int x, int y) => Win32.SetCursorPos(x, y);
}
