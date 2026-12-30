using Brinquito.Core.Modelo;
using Brinquito.Core.Puertos;
using Microsoft.Win32;

namespace Brinquito.Windows;

/// <summary>
/// <see cref="IDesktopLayout"/> de Windows: los monitores de <see cref="Screen.AllScreens"/>, guardados y
/// actualizados cuando cambia la pantalla (RF-2.2).
/// </summary>
public sealed class WindowsDesktop : IDesktopLayout, IDisposable
{
    private volatile IReadOnlyList<PixelRect> _monitores = Leer();

    public WindowsDesktop() => SystemEvents.DisplaySettingsChanged += AlCambiar;

    public IReadOnlyList<PixelRect> Monitors => _monitores;

    public void Dispose() => SystemEvents.DisplaySettingsChanged -= AlCambiar;

    private static PixelRect[] Leer() =>
        [.. Screen.AllScreens.Select(s => new PixelRect(s.Bounds.Left, s.Bounds.Top, s.Bounds.Right, s.Bounds.Bottom))];

    private void AlCambiar(object? sender, EventArgs e) => _monitores = Leer();
}
