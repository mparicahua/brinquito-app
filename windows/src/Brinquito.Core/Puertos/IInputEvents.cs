using Brinquito.Core.Modelo;
using Brinquito.Core.Protocolo;

namespace Brinquito.Core.Puertos;

/// <summary>
/// Puerto de entrada: lo que pasa en la PC y le interesa al núcleo. Lo implementa el adaptador de Windows
/// (Raw Input, gancho de teclado y avisos de sesión). Los eventos pueden llegar desde un hilo que no es el
/// de la interfaz; el núcleo no debe bloquearlos.
/// </summary>
public interface IInputEvents
{
    /// <summary>Movimiento crudo del mouse (RF-3, RF-4).</summary>
    event Action<MouseMove>? MouseMoved;

    /// <summary>Estado completo de los botones (RF-5.1, RF-5.2).</summary>
    event Action<MouseButtons>? ButtonsChanged;

    /// <summary>Pasos de la rueda vertical; positivo hacia arriba, como en Windows (RF-5.3).</summary>
    event Action<int>? WheelTurned;

    /// <summary>
    /// Cambió el estado del teclado que va al dispositivo (hito 2, RF-9). Lo calcula <c>KeyRouter</c>; solo llega
    /// mientras el teclado está capturado.
    /// </summary>
    event Action<Teclas>? KeysChanged;

    /// <summary>Se presionó la tecla de regreso, por defecto <c>Ctrl</c> derecho (RF-6.1, ADR 0003).</summary>
    event Action? ReturnKeyPressed;

    /// <summary>Se bloqueó la sesión de Windows o se abrió la pantalla de <c>Ctrl+Alt+Supr</c> (RF-7.4).</summary>
    event Action? SessionLocked;
}
