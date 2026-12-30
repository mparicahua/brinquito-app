using System.Runtime.InteropServices;

namespace Brinquito.Windows;

/// <summary>
/// Ganchos de bajo nivel de mouse y teclado (ADR 0007, ADR 0003). El de mouse solo lee una bandera y descarta los
/// eventos en Modo dispositivo; nunca espera nada, porque Windows quita un gancho lento. Si Brinquito se cierra o
/// falla, Windows quita los ganchos solo y el mouse vuelve (RF-7.3).
/// </summary>
internal static unsafe class LowLevelHooks
{
    private static volatile bool s_bloquearMouse;
    private static IntPtr s_ganchoMouse;
    private static IntPtr s_ganchoTeclado;
    private static Action<int, bool>? s_tecla;

    /// <summary>Mientras sea <c>true</c>, el mouse no llega a Windows (RF-3.5).</summary>
    public static bool BloquearMouse
    {
        get => s_bloquearMouse;
        set => s_bloquearMouse = value;
    }

    /// <summary>Instala los dos ganchos en el hilo actual, que necesita un bucle de mensajes.</summary>
    /// <param name="alPresionar">Se llama con la tecla virtual y si se bajó (<c>true</c>) o se soltó.</param>
    public static void Instalar(Action<int, bool> alPresionar)
    {
        s_tecla = alPresionar;
        var modulo = Win32.GetModuleHandleW(null);
        s_ganchoMouse = Win32.SetWindowsHookExW(Win32.WH_MOUSE_LL, &AlMouse, modulo, 0);
        s_ganchoTeclado = Win32.SetWindowsHookExW(Win32.WH_KEYBOARD_LL, &AlTeclado, modulo, 0);
        if (s_ganchoMouse == IntPtr.Zero || s_ganchoTeclado == IntPtr.Zero)
        {
            Quitar();
            throw new InvalidOperationException($"No pude instalar los ganchos de mouse y teclado (error {Marshal.GetLastPInvokeError()}).");
        }
    }

    public static void Quitar()
    {
        s_bloquearMouse = false;
        if (s_ganchoMouse != IntPtr.Zero)
        {
            Win32.UnhookWindowsHookEx(s_ganchoMouse);
            s_ganchoMouse = IntPtr.Zero;
        }

        if (s_ganchoTeclado != IntPtr.Zero)
        {
            Win32.UnhookWindowsHookEx(s_ganchoTeclado);
            s_ganchoTeclado = IntPtr.Zero;
        }

        s_tecla = null;
    }

    [UnmanagedCallersOnly]
    private static IntPtr AlMouse(int codigo, IntPtr wParam, IntPtr lParam)
    {
        if (codigo >= 0 && s_bloquearMouse)
        {
            return 1;
        }

        return Win32.CallNextHookEx(IntPtr.Zero, codigo, wParam, lParam);
    }

    [UnmanagedCallersOnly]
    private static IntPtr AlTeclado(int codigo, IntPtr wParam, IntPtr lParam)
    {
        if (codigo >= 0)
        {
            var datos = (Win32.KBDLLHOOKSTRUCT*)lParam;
            if ((datos->Flags & Win32.LLKHF_INJECTED) == 0)
            {
                var mensaje = (int)wParam;
                var baja = mensaje is Win32.WM_KEYDOWN or Win32.WM_SYSKEYDOWN;
                var sube = mensaje is Win32.WM_KEYUP or Win32.WM_SYSKEYUP;
                if (baja || sube)
                {
                    try
                    {
                        s_tecla?.Invoke((int)datos->VkCode, baja);
                    }
#pragma warning disable CA1031 // Una excepción no puede salir de un gancho nativo.
                    catch (Exception)
#pragma warning restore CA1031
                    {
                    }
                }
            }
        }

        return Win32.CallNextHookEx(IntPtr.Zero, codigo, wParam, lParam);
    }
}
