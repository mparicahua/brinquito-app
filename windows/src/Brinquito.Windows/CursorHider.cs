namespace Brinquito.Windows;

/// <summary>
/// Oculta el puntero de la PC en Modo dispositivo con una ventana casi transparente de 3×3 px, siempre encima y
/// sin activarse, colocada bajo el puntero quieto; responde <c>WM_SETCURSOR</c> sin cursor (RF-3.4, ADR 0007).
/// No cambia el cursor de todo el sistema ni encierra el puntero: si Brinquito se cae, la ventana desaparece con él.
/// </summary>
internal sealed class CursorHider : NativeWindow, IDisposable
{
    public CursorHider()
    {
        CreateHandle(new CreateParams
        {
            Caption = "Brinquito",
            Style = Win32.WS_POPUP,
            ExStyle = Win32.WS_EX_TOPMOST | Win32.WS_EX_TOOLWINDOW | Win32.WS_EX_NOACTIVATE | Win32.WS_EX_LAYERED,
            Width = 3,
            Height = 3,
        });

        // Alfa 1 de 255: invisible a la vista, pero sigue recibiendo el mouse (con alfa 0, Windows lo atraviesa).
        Win32.SetLayeredWindowAttributes(Handle, 0, 1, Win32.LWA_ALPHA);
    }

    /// <summary>Pone la ventana bajo el punto (x, y) y oculta el puntero.</summary>
    public void Mostrar(int x, int y)
    {
        Win32.SetWindowPos(Handle, Win32.HWND_TOPMOST, x - 1, y - 1, 3, 3, Win32.SWP_NOACTIVATE | Win32.SWP_SHOWWINDOW);

        // Un ida y vuelta de un píxel, dentro de la ventana, hace que Windows pregunte el cursor (WM_SETCURSOR).
        Win32.SetCursorPos(x - 1, y);
        Win32.SetCursorPos(x, y);
    }

    /// <summary>Quita la ventana; el puntero vuelve a verse al moverse.</summary>
    public void Ocultar() => Win32.ShowWindow(Handle, Win32.SW_HIDE);

    public void Dispose() => DestroyHandle();

    protected override void WndProc(ref Message m)
    {
        switch (m.Msg)
        {
            case Win32.WM_SETCURSOR:
                Win32.SetCursor(IntPtr.Zero);
                m.Result = 1;
                return;
            case Win32.WM_MOUSEACTIVATE:
                m.Result = Win32.MA_NOACTIVATE;
                return;
            default:
                base.WndProc(ref m);
                return;
        }
    }
}
