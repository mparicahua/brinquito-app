namespace Brinquito.Windows;

/// <summary>
/// Constantes de la API de Windows que usará el adaptador (ADR 0007). Las llamadas nativas se añaden
/// en la Fase 4 (tareas T4.5 y T5.1).
/// </summary>
internal static class Win32
{
    /// <summary>Mensaje de Raw Input.</summary>
    public const int WM_INPUT = 0x00FF;

    /// <summary>Recibir Raw Input aunque la ventana no tenga el foco.</summary>
    public const int RIDEV_INPUTSINK = 0x00000100;

    /// <summary>Gancho de mouse de bajo nivel.</summary>
    public const int WH_MOUSE_LL = 14;

    /// <summary>Gancho de teclado de bajo nivel.</summary>
    public const int WH_KEYBOARD_LL = 13;

    /// <summary>Tecla <c>Ctrl</c> derecho, la tecla de regreso por defecto (ADR 0003).</summary>
    public const int VK_RCONTROL = 0xA3;
}
