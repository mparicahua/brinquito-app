using System.Runtime.InteropServices;
using Brinquito.Core.Puertos;

namespace Brinquito.Windows;

/// <summary>
/// Portapapeles de Windows para el hito 3 (design.md §12.3): una ventana solo de mensajes con
/// <c>AddClipboardFormatListener</c> lee el texto en cada <c>WM_CLIPBOARDUPDATE</c> y mira si el programa que copió lo
/// marcó para no compartirlo (RF-16.1). Se crea y se usa en el hilo de la interfaz; <see cref="Escribir"/> se puede
/// llamar desde cualquier hilo y no bloquea.
/// </summary>
public sealed unsafe class WindowsClipboard : NativeWindow, ILocalClipboard, IDisposable
{
    private const int Intentos = 10;
    private static readonly TimeSpan EntreIntentos = TimeSpan.FromMilliseconds(20);

    // Formatos con los que un programa pide que lo copiado no se comparta ni quede en el historial (RF-16.1).
    private static readonly uint Excluir = Win32.RegisterClipboardFormat("ExcludeClipboardContentFromMonitorProcessing");
    private static readonly uint AOtrosDispositivos = Win32.RegisterClipboardFormat("CanUploadToCloudClipboard");
    private static readonly uint AlHistorial = Win32.RegisterClipboardFormat("CanIncludeInClipboardHistory");
    private static readonly uint IgnorarVisor = Win32.RegisterClipboardFormat("Clipboard Viewer Ignore");

    private readonly SynchronizationContext _interfaz;
    private bool _cerrado;

    public WindowsClipboard()
    {
        _interfaz = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
        CreateHandle(new CreateParams { Caption = "Brinquito portapapeles", Parent = Win32.HWND_MESSAGE });
        Win32.AddClipboardFormatListener(Handle);

        // Lo que ya estaba copiado antes de abrir Brinquito también cuenta para el primer salto.
        _interfaz.Post(_ => AlCambiar(), null);
    }

    /// <inheritdoc/>
    public event Action<string?, bool>? TextoCambiado;

    /// <summary>No se pudo escribir: otro programa tenía el portapapeles abierto. Se avisa en el hilo de la interfaz.</summary>
    public event Action<string>? FalloAlEscribir;

    /// <inheritdoc/>
    public void Escribir(string texto) => _interfaz.Post(_ => EscribirAhora(texto), null);

    public void Dispose()
    {
        if (_cerrado)
        {
            return;
        }

        _cerrado = true;
        Win32.RemoveClipboardFormatListener(Handle);
        DestroyHandle();
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == Win32.WM_CLIPBOARDUPDATE)
        {
            AlCambiar();
        }

        base.WndProc(ref m);
    }

    private void AlCambiar()
    {
        if (_cerrado || !Abrir())
        {
            return;
        }

        string? texto;
        bool privado;
        try
        {
            privado = Win32.IsClipboardFormatAvailable(Excluir)
                || Win32.IsClipboardFormatAvailable(IgnorarVisor)
                || DwordEnCero(AOtrosDispositivos)
                || DwordEnCero(AlHistorial);
            texto = LeerTexto();
        }
        finally
        {
            Win32.CloseClipboard();
        }

        TextoCambiado?.Invoke(texto, privado);
    }

    private void EscribirAhora(string texto)
    {
        if (_cerrado)
        {
            return;
        }

        if (!Abrir())
        {
            FalloAlEscribir?.Invoke("No pude escribir en el portapapeles de la PC: otro programa lo tenía abierto.");
            return;
        }

        try
        {
            Win32.EmptyClipboard();
            var bytes = (nuint)((texto.Length + 1) * sizeof(char));
            var memoria = Win32.GlobalAlloc(Win32.GMEM_MOVEABLE, bytes);
            if (memoria == IntPtr.Zero)
            {
                return;
            }

            var destino = (char*)Win32.GlobalLock(memoria);
            texto.AsSpan().CopyTo(new Span<char>(destino, texto.Length));
            destino[texto.Length] = '\0';
            Win32.GlobalUnlock(memoria);

            // Si Windows acepta la memoria, pasa a ser suya; si no, hay que liberarla.
            if (Win32.SetClipboardData(Win32.CF_UNICODETEXT, memoria) == IntPtr.Zero)
            {
                Win32.GlobalFree(memoria);
                FalloAlEscribir?.Invoke("No pude escribir en el portapapeles de la PC.");
            }
        }
        finally
        {
            Win32.CloseClipboard();
        }
    }

    /// <summary>Abre el portapapeles; si otro programa lo tiene abierto, reintenta un momento.</summary>
    private bool Abrir()
    {
        for (var i = 0; i < Intentos; i++)
        {
            if (Win32.OpenClipboard(Handle))
            {
                return true;
            }

            Thread.Sleep(EntreIntentos);
        }

        return false;
    }

    private static string? LeerTexto()
    {
        if (!Win32.IsClipboardFormatAvailable(Win32.CF_UNICODETEXT))
        {
            return null;
        }

        var memoria = Win32.GetClipboardData(Win32.CF_UNICODETEXT);
        if (memoria == IntPtr.Zero)
        {
            return null;
        }

        var origen = Win32.GlobalLock(memoria);
        if (origen == IntPtr.Zero)
        {
            return null;
        }

        try
        {
            var maximo = (int)(Win32.GlobalSize(memoria) / sizeof(char));
            var texto = new ReadOnlySpan<char>((char*)origen, maximo);
            var fin = texto.IndexOf('\0');
            return new string(fin >= 0 ? texto[..fin] : texto);
        }
        finally
        {
            Win32.GlobalUnlock(memoria);
        }
    }

    /// <summary>¿El formato está y trae un DWORD en 0? (así se pide "no compartir" con los formatos de Windows).</summary>
    private static bool DwordEnCero(uint formato)
    {
        if (formato == 0 || !Win32.IsClipboardFormatAvailable(formato))
        {
            return false;
        }

        var memoria = Win32.GetClipboardData(formato);
        if (memoria == IntPtr.Zero || Win32.GlobalSize(memoria) < sizeof(uint))
        {
            return false;
        }

        var p = Win32.GlobalLock(memoria);
        if (p == IntPtr.Zero)
        {
            return false;
        }

        try
        {
            return Marshal.ReadInt32(p) == 0;
        }
        finally
        {
            Win32.GlobalUnlock(memoria);
        }
    }
}
