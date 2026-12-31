using Brinquito.Core.Logica;
using Brinquito.Core.Modelo;
using MouseButtons = Brinquito.Core.Modelo.MouseButtons;
using Brinquito.Core.Protocolo;
using Brinquito.Core.Puertos;
using Microsoft.Win32;

namespace Brinquito.Windows;

/// <summary>
/// <see cref="IInputEvents"/> de Windows: Raw Input para el mouse, gancho de teclado para el teclado del dispositivo
/// y la tecla de regreso (<c>Ctrl</c> derecho, ADR 0003, design.md §11) y avisos de sesión para <c>Win+L</c> (RF-7.4).
/// </summary>
/// <remarks>
/// <c>Ctrl+Alt+Supr</c> no llega a ningún gancho; por eso, en cuanto <c>Ctrl</c> y <c>Alt</c> reales están abajo a
/// la vez, <see cref="KeyRouter"/> lo dice, se avisa <see cref="SessionLocked"/> y el mouse vuelve a la PC antes de
/// que aparezca esa pantalla (RF-11.3). Se crea y se usa en el hilo de la interfaz.
/// </remarks>
public sealed class WindowsInput : IInputEvents, IDisposable
{
    private readonly RawMouseInput _raw;
    private readonly KeyRouter _teclado;

    /// <param name="teclado">El mismo <see cref="KeyRouter"/> que usa el controlador.</param>
    public WindowsInput(TimeProvider tiempo, KeyRouter teclado)
    {
        ArgumentNullException.ThrowIfNull(teclado);
        _teclado = teclado;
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

    public event Action<Teclas>? KeysChanged;

    public event Action? ReturnKeyPressed;

    public event Action? SessionLocked;

    public void Dispose()
    {
        SystemEvents.SessionSwitch -= AlCambiarSesion;
        LowLevelHooks.Quitar();
        _raw.Dispose();
    }

    private bool AlTeclado(KeyStroke tecla)
    {
        var decision = _teclado.Procesar(tecla);
        switch (decision.Accion)
        {
            case AccionDeTecla.Teclas when decision.Teclas is not null:
                KeysChanged?.Invoke(decision.Teclas);
                break;
            case AccionDeTecla.Regreso:
                ReturnKeyPressed?.Invoke();
                break;
            case AccionDeTecla.CtrlAlt:
                SessionLocked?.Invoke();
                break;
        }

        return decision.Consumir;
    }

    private void AlCambiarSesion(object? sender, SessionSwitchEventArgs e)
    {
        if (e.Reason is SessionSwitchReason.SessionLock or SessionSwitchReason.ConsoleDisconnect or SessionSwitchReason.RemoteDisconnect)
        {
            SessionLocked?.Invoke();
        }
    }
}
