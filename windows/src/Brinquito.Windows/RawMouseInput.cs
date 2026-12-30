using System.Runtime.InteropServices;
using Brinquito.Core.Modelo;
using MouseButtons = Brinquito.Core.Modelo.MouseButtons;

namespace Brinquito.Windows;

/// <summary>
/// Lee el mouse con Raw Input (<c>WM_INPUT</c>, ADR 0007): movimiento crudo sin la aceleración de Windows, que sigue
/// llegando aunque el puntero esté quieto o bloqueado por el gancho. También botones y rueda.
/// </summary>
/// <remarks>
/// Usa una ventana oculta propia con <c>RIDEV_INPUTSINK</c> para recibir el mouse sin tener el foco. Tiene que
/// crearse en el hilo de la interfaz (el que corre <c>Application.Run</c>).
/// </remarks>
internal sealed unsafe class RawMouseInput : NativeWindow, IDisposable
{
    private const int UnPasoDeRueda = 120;

    private readonly TimeProvider _tiempo;
    private MouseButtons _botones;
    private int _restoRueda;
    private (int X, int Y)? _ultimoAbsoluto;

    public RawMouseInput(TimeProvider tiempo)
    {
        _tiempo = tiempo;
        CreateHandle(new CreateParams { Caption = "Brinquito Raw Input" });
        var dispositivo = new Win32.RAWINPUTDEVICE
        {
            UsagePage = 0x01, // Generic Desktop
            Usage = 0x02, // Mouse
            Flags = Win32.RIDEV_INPUTSINK,
            Target = Handle,
        };
        if (!Win32.RegisterRawInputDevices(&dispositivo, 1, (uint)sizeof(Win32.RAWINPUTDEVICE)))
        {
            throw new InvalidOperationException($"No pude registrar el mouse con Raw Input (error {Marshal.GetLastPInvokeError()}).");
        }
    }

    public event Action<MouseMove>? Movido;

    public event Action<MouseButtons>? BotonesCambiados;

    public event Action<int>? RuedaGirada;

    public void Dispose() => DestroyHandle();

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == Win32.WM_INPUT)
        {
            Procesar(m.LParam);
        }

        base.WndProc(ref m);
    }

    private void Procesar(IntPtr rawInput)
    {
        var tamanoCabecera = (uint)(8 + (2 * IntPtr.Size)); // RAWINPUTHEADER
        var datos = stackalloc byte[128];
        uint tamano = 128;
        if (Win32.GetRawInputData(rawInput, Win32.RID_INPUT, datos, &tamano, tamanoCabecera) == uint.MaxValue)
        {
            return;
        }

        if (*(uint*)datos != Win32.RIM_TYPEMOUSE)
        {
            return;
        }

        // RAWMOUSE empieza después de la cabecera: usFlags (2) + relleno (2), usButtonFlags (2), usButtonData (2),
        // ulRawButtons (4), lLastX (4), lLastY (4).
        var raton = datos + tamanoCabecera;
        var banderas = *(ushort*)raton;
        var botones = *(ushort*)(raton + 4);
        var datoBoton = *(short*)(raton + 6);
        var x = *(int*)(raton + 12);
        var y = *(int*)(raton + 16);

        var (dx, dy) = (banderas & Win32.MOUSE_MOVE_ABSOLUTE) != 0 ? DesdeAbsoluto(x, y, banderas) : (x, y);
        if (dx != 0 || dy != 0)
        {
            Win32.GetCursorPos(out var cursor);
            Movido?.Invoke(new MouseMove(dx, dy, cursor.X, cursor.Y, _tiempo.GetTimestamp()));
        }

        var nuevos = _botones;
        nuevos = Cambiar(nuevos, botones, Win32.RI_MOUSE_LEFT_BUTTON_DOWN, Win32.RI_MOUSE_LEFT_BUTTON_UP, MouseButtons.Left);
        nuevos = Cambiar(nuevos, botones, Win32.RI_MOUSE_RIGHT_BUTTON_DOWN, Win32.RI_MOUSE_RIGHT_BUTTON_UP, MouseButtons.Right);
        nuevos = Cambiar(nuevos, botones, Win32.RI_MOUSE_MIDDLE_BUTTON_DOWN, Win32.RI_MOUSE_MIDDLE_BUTTON_UP, MouseButtons.Middle);
        if (nuevos != _botones)
        {
            _botones = nuevos;
            BotonesCambiados?.Invoke(nuevos);
        }

        if ((botones & Win32.RI_MOUSE_WHEEL) != 0)
        {
            _restoRueda += datoBoton;
            var pasos = _restoRueda / UnPasoDeRueda;
            if (pasos != 0)
            {
                _restoRueda -= pasos * UnPasoDeRueda;
                RuedaGirada?.Invoke(pasos);
            }
        }
    }

    private static MouseButtons Cambiar(MouseButtons actual, ushort banderas, ushort baja, ushort sube, MouseButtons boton)
    {
        if ((banderas & baja) != 0)
        {
            actual |= boton;
        }

        if ((banderas & sube) != 0)
        {
            actual &= ~boton;
        }

        return actual;
    }

    /// <summary>
    /// Algunos dispositivos (escritorio remoto, máquinas virtuales, tabletas) dan posiciones absolutas de 0 a 65535:
    /// se convierten a píxeles y se restan a la anterior.
    /// </summary>
    private (int Dx, int Dy) DesdeAbsoluto(int x, int y, ushort banderas)
    {
        var virtual_ = (banderas & Win32.MOUSE_VIRTUAL_DESKTOP) != 0;
        var ancho = Win32.GetSystemMetrics(virtual_ ? Win32.SM_CXVIRTUALSCREEN : Win32.SM_CXSCREEN);
        var alto = Win32.GetSystemMetrics(virtual_ ? Win32.SM_CYVIRTUALSCREEN : Win32.SM_CYSCREEN);
        var px = (int)((long)x * ancho / 65536);
        var py = (int)((long)y * alto / 65536);
        var anterior = _ultimoAbsoluto;
        _ultimoAbsoluto = (px, py);
        return anterior is { } a ? (px - a.X, py - a.Y) : (0, 0);
    }
}
