using Brinquito.Core.Puertos;

namespace Brinquito.Windows;

/// <summary>
/// <see cref="ILocalMouse"/> de Windows: la bandera del gancho bloquea el mouse al instante, desde cualquier hilo,
/// y el trabajo con ventanas (ocultar el puntero, colocarlo) se manda al hilo de la interfaz sin esperar, para que
/// un aviso desde el hilo de la conexión nunca se trabe con el hilo del mouse.
/// </summary>
public sealed class WindowsMouse : ILocalMouse, IDisposable
{
    private readonly CursorHider _oculto = new();
    private readonly SynchronizationContext _interfaz;

    /// <summary>Se crea en el hilo de la interfaz.</summary>
    public WindowsMouse()
    {
        _interfaz = SynchronizationContext.Current
            ?? throw new InvalidOperationException("WindowsMouse se crea en el hilo de la interfaz.");
    }

    public void Capture()
    {
        Win32.GetCursorPos(out var p);
        LowLevelHooks.BloquearMouse = true;
        _interfaz.Post(_ => _oculto.Mostrar(p.X, p.Y), null);
    }

    public void Release()
    {
        // Primero la bandera: desde aquí el mouse ya es de Windows, pase lo que pase después (RF-7).
        LowLevelHooks.BloquearMouse = false;
        _interfaz.Post(
            _ =>
            {
                try
                {
                    _oculto.Ocultar();
                }
#pragma warning disable CA1031 // Liberar nunca lanza (contrato de ILocalMouse).
                catch (Exception)
#pragma warning restore CA1031
                {
                }
            },
            null);
    }

    public void MoveCursorTo(int x, int y) => _interfaz.Post(_ => Win32.SetCursorPos(x, y), null);

    public void Dispose()
    {
        LowLevelHooks.BloquearMouse = false;
        _oculto.Dispose();
    }
}
