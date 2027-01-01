using Brinquito.Core.Modelo;
using Brinquito.Core.Protocolo;
using Brinquito.Core.Puertos;

namespace Brinquito.Core.Tests.Dobles;

/// <summary>Escritorio con monitores fijos.</summary>
internal sealed class EscritorioFijo(params PixelRect[] monitores) : IDesktopLayout
{
    public static EscritorioFijo Uno1920x1080 => new(new PixelRect(0, 0, 1920, 1080));

    public IReadOnlyList<PixelRect> Monitors { get; set; } = monitores;
}

/// <summary>Entrada de la PC que se dispara a mano.</summary>
internal sealed class EntradaFalsa : IInputEvents
{
    public event Action<MouseMove>? MouseMoved;

    public event Action<MouseButtons>? ButtonsChanged;

    public event Action<int>? WheelTurned;

    public event Action<Teclas>? KeysChanged;

    public event Action? ReturnKeyPressed;

    public event Action? SessionLocked;

    public bool TieneSuscriptores => MouseMoved is not null;

    public void Mover(int dx, int dy, int x, int y, long timestamp) => MouseMoved?.Invoke(new MouseMove(dx, dy, x, y, timestamp));

    public void Botones(MouseButtons b) => ButtonsChanged?.Invoke(b);

    public void Rueda(int pasos) => WheelTurned?.Invoke(pasos);

    public void Teclas(Teclas teclas) => KeysChanged?.Invoke(teclas);

    public void Regreso() => ReturnKeyPressed?.Invoke();

    public void Bloqueo() => SessionLocked?.Invoke();
}

/// <summary>Mouse de la PC que graba las órdenes en orden.</summary>
internal sealed class MouseLocalGrabador : ILocalMouse
{
    public List<string> Ordenes { get; } = [];

    public bool Falla { get; set; }

    public void Capture() => Ordenes.Add("capturar");

    public void Release()
    {
        Ordenes.Add("liberar");
        if (Falla)
        {
            throw new InvalidOperationException("falla a propósito");
        }
    }

    public void MoveCursorTo(int x, int y) => Ordenes.Add($"mover {x},{y}");
}

/// <summary>Agente que guarda lo que se le manda.</summary>
internal sealed class AgenteGrabador : IAgentLink
{
    public List<Mensaje> Mensajes { get; } = [];

    public void Enviar(Mensaje mensaje) => Mensajes.Add(mensaje);
}

/// <summary>Portapapeles de la PC en memoria: se copia a mano y guarda lo que Brinquito escribe.</summary>
internal sealed class PortapapelesLocalFalso : ILocalClipboard
{
    public event Action<string?, bool>? TextoCambiado;

    public List<string> Escritos { get; } = [];

    public bool FallaAlEscribir { get; set; }

    public void Copiar(string? texto, bool privado = false) => TextoCambiado?.Invoke(texto, privado);

    public void Escribir(string texto)
    {
        if (FallaAlEscribir)
        {
            throw new InvalidOperationException("otro programa tiene el portapapeles abierto");
        }

        Escritos.Add(texto);
        TextoCambiado?.Invoke(texto, false);
    }

    public bool TieneSuscriptores => TextoCambiado is not null;
}
