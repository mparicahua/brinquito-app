using Brinquito.Core.Modelo;
using MouseButtons = Brinquito.Core.Modelo.MouseButtons;
using Brinquito.Core.Puertos;
using Microsoft.Win32;

namespace Brinquito.Windows;

/// <summary>
/// <see cref="IInputEvents"/> de Windows: Raw Input para el mouse, gancho de teclado para la tecla de regreso
/// (<c>Ctrl</c> derecho, ADR 0003) y avisos de sesión para <c>Win+L</c> (RF-7.4).
/// </summary>
/// <remarks>
/// <c>Ctrl+Alt+Supr</c> no llega a ningún gancho; por eso, en cuanto <c>Ctrl</c> y <c>Alt</c> están abajo a la
/// vez, se avisa <see cref="SessionLocked"/> y el mouse vuelve a la PC antes de que aparezca esa pantalla.
/// Se crea y se usa en el hilo de la interfaz.
/// </remarks>
public sealed class WindowsInput : IInputEvents, IDisposable
{
    private readonly RawMouseInput _raw;
    private bool _ctrlDerecho;
    private bool _ctrl;
    private bool _alt;

    public WindowsInput(TimeProvider tiempo)
    {
        _raw = new RawMouseInput(tiempo);
        _raw.Movido += m => MouseMoved?.Invoke(m);
        _raw.BotonesCambiados += b => ButtonsChanged?.Invoke(b);
        _raw.RuedaGirada += p => WheelTurned?.Invoke(p);
        LowLevelHooks.Instalar(AlTeclado);
        SystemEvents.SessionSwitch += AlCambiarSesion;
    }

    public event Action<MouseMove>? MouseMoved;

    public event Action<MouseButtons>? ButtonsChanged;

    public event Action<int>? WheelTurned;

    public event Action? ReturnKeyPressed;

    public event Action? SessionLocked;

    public void Dispose()
    {
        SystemEvents.SessionSwitch -= AlCambiarSesion;
        LowLevelHooks.Quitar();
        _raw.Dispose();
    }

    private void AlTeclado(int tecla, bool baja)
    {
        switch (tecla)
        {
            case Win32.VK_RCONTROL:
                if (baja && !_ctrlDerecho)
                {
                    ReturnKeyPressed?.Invoke();
                }

                _ctrlDerecho = baja;
                _ctrl = baja;
                break;
            case Win32.VK_LCONTROL:
                _ctrl = baja;
                break;
            case Win32.VK_LMENU or Win32.VK_RMENU:
                _alt = baja;
                break;
        }

        if (_ctrl && _alt)
        {
            SessionLocked?.Invoke();
        }
    }

    private void AlCambiarSesion(object? sender, SessionSwitchEventArgs e)
    {
        if (e.Reason is SessionSwitchReason.SessionLock or SessionSwitchReason.ConsoleDisconnect or SessionSwitchReason.RemoteDisconnect)
        {
            SessionLocked?.Invoke();
        }
    }
}
