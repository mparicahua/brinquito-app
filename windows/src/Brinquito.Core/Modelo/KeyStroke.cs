namespace Brinquito.Core.Modelo;

/// <summary>
/// Una tecla que bajó o subió en la PC, como la entrega el gancho de teclado de Windows (design.md §11.2).
/// </summary>
/// <param name="VirtualKey">Tecla virtual de Windows (por ejemplo, <c>0xA3</c> para <c>Ctrl</c> derecho).</param>
/// <param name="ScanCode">
/// Código de exploración tal como llega: el byte bajo es la posición de la tecla, y Windows le suma <c>0x200</c> al
/// <c>Ctrl</c> izquierdo falso que agrega cuando se presiona <c>AltGr</c>.
/// </param>
/// <param name="Extended">La tecla es extendida (prefijo E0): flechas, <c>Supr</c>, teclas derechas…</param>
/// <param name="Down"><c>true</c> si bajó (también las repeticiones), <c>false</c> si subió.</param>
public readonly record struct KeyStroke(int VirtualKey, int ScanCode, bool Extended, bool Down);
