namespace Brinquito.Core.Modelo;

/// <summary>
/// Botones del mouse como máscara de bits. Los valores son los del mensaje <c>BOTONES</c> del protocolo
/// (design.md §6) y los del reporte HID del agente: no se pueden cambiar sin cambiar el protocolo.
/// </summary>
[Flags]
public enum MouseButtons : byte
{
    None = 0,
    Left = 1 << 0,
    Right = 1 << 1,
    Middle = 1 << 2,
}
