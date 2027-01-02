using Brinquito.Core.Archivos;
using Brinquito.Core.Logica;
using Brinquito.Core.Modelo;
using Brinquito.Core.Puertos;
using Brinquito.Windows;

namespace Brinquito.App;

/// <summary>A quién se le mandarían los archivos ahora, o por qué no se puede (RF-A1.6).</summary>
/// <param name="Equipo">Nombre del equipo activo, o <c>null</c> si no se puede mandar.</param>
/// <param name="Motivo">Por qué no se puede, si <paramref name="Equipo"/> es <c>null</c>.</param>
internal sealed record DestinoDeArchivos(string? Equipo, string? Motivo);

/// <summary>
/// La tarjeta "Soltar aquí" del borde de salto (RF-A1, specs/hito4-archivos.md §2.3 y §2.4): aparece cuando
/// <see cref="VigiaDeArrastre"/> lo dice, recibe archivos del Explorador con el arrastre de Windows y se esconde
/// sola. Nunca toma el foco, para no cortar el arrastre. Es el prototipo de docs/prototipos/zona-de-soltar.ps1
/// (probado en la laptop, PA0.7), ya dentro de Brinquito.
/// </summary>
internal sealed class VentanaZonaDeSoltar : Form
{
    private const int Ancho = 280;
    private const int Alto = 120;

    private static readonly Color Fondo = Color.FromArgb(28, 28, 28);
    private static readonly Color Acento = Color.FromArgb(61, 217, 193);
    private static readonly Color Aviso = Color.FromArgb(240, 180, 40);

    private readonly VigiaDeArrastre _vigia;
    private readonly IDesktopLayout _escritorio;
    private readonly Func<bool> _puedeVigilar;
    private readonly Func<JumpEdge> _borde;
    private readonly Func<DestinoDeArchivos> _destino;
    private readonly VigiaDeInterfaz _interfaz;
    private readonly Action<string> _registrar;
    private readonly System.Windows.Forms.Timer _reloj = new() { Interval = 30 };
    private string _texto = string.Empty;
    private Color _color = Acento;
    private DateTime _esconderEn = DateTime.MaxValue;
    private bool _arrastreEncima;
    private bool _falloAvisado;

    /// <param name="vigia">Decide cuándo aparecer.</param>
    /// <param name="escritorio">Monitores, para ponerla en el borde.</param>
    /// <param name="puedeVigilar">
    /// Falso con el mouse en el celular: ahí no hay arrastres de Windows. Se llama cada 30 ms en el hilo de la interfaz,
    /// así que no puede esperar ningún candado.
    /// </param>
    /// <param name="borde">Borde de salto del equipo activo (RF-E3). Igual: sin esperar.</param>
    /// <param name="destino">A qué equipo se mandaría.</param>
    /// <param name="interfaz">Para anotar en qué está la interfaz si se traba.</param>
    /// <param name="registrar">Registro, para un error de la tarjeta (se anota una sola vez).</param>
    public VentanaZonaDeSoltar(
        VigiaDeArrastre vigia,
        IDesktopLayout escritorio,
        Func<bool> puedeVigilar,
        Func<JumpEdge> borde,
        Func<DestinoDeArchivos> destino,
        VigiaDeInterfaz interfaz,
        Action<string> registrar)
    {
        _vigia = vigia;
        _escritorio = escritorio;
        _puedeVigilar = puedeVigilar;
        _borde = borde;
        _destino = destino;
        _interfaz = interfaz;
        _registrar = registrar;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        ShowInTaskbar = false;
        Size = new Size(Ancho, Alto);
        BackColor = Fondo;
        Font = new Font("Segoe UI", 11f);
        AllowDrop = true;
        DoubleBuffered = true;
        DragEnter += AlEntrar;
        DragOver += AlPasar;
        DragDrop += AlSoltar;
        DragLeave += AlSalir;
        _reloj.Tick += AlTic;
    }

    /// <summary>Soltaron archivos o carpetas del disco en la tarjeta, con un equipo listo.</summary>
    public event Action<string[]>? Soltado;

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x08000000 | 0x00000080; // WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW
            return cp;
        }
    }

    /// <summary>Empieza a vigilar el borde.</summary>
    public void Empezar()
    {
        CreateHandle();
        _reloj.Start();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _reloj.Dispose();
        }

        base.Dispose(disposing);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var linea = new Pen(_color, 3);
        e.Graphics.DrawRectangle(linea, 1, 1, Width - 3, Height - 3);
        var area = ClientRectangle;
        area.Inflate(-16, -12);
        TextRenderer.DrawText(e.Graphics, _texto, Font, area, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
    }

    private void AlTic(object? sender, EventArgs e)
    {
        _interfaz.Paso = "tarjeta del borde: revisar";
        try
        {
            Revisar();
        }
#pragma warning disable CA1031 // La tarjeta es un extra: un error suyo no puede dejar sin mouse ni menú al resto.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            if (!_falloAvisado)
            {
                _falloAvisado = true;
                _registrar("Error en la tarjeta del borde: " + ex);
            }
        }

        _interfaz.Paso = "libre";
    }

    private void Revisar()
    {
        var (x, y) = PunteroDeWindows.Posicion();
        var boton = PunteroDeWindows.BotonPrincipalPresionado();
        if (!Visible)
        {
            if (!_puedeVigilar())
            {
                _vigia.Revisar(x, y, false);
                return;
            }

            var borde = _borde();
            if (borde != _vigia.Borde)
            {
                _vigia.Borde = borde;
            }
            if (_vigia.Revisar(x, y, boton))
            {
                Mostrar(x, y);
            }

            return;
        }

        if (!boton && !_arrastreEncima && _esconderEn == DateTime.MaxValue)
        {
            _esconderEn = DateTime.UtcNow.AddMilliseconds(500); // no era un arrastre de archivos, o lo soltó afuera
        }

        if (DateTime.UtcNow >= _esconderEn)
        {
            Esconder();
        }
    }

    private void Mostrar(int x, int y)
    {
        _interfaz.Paso = "tarjeta del borde: mostrar";
        var r = VigiaDeArrastre.Tarjeta(_escritorio.Monitors, _vigia.Borde, x, y, Ancho, Alto);
        Bounds = new Rectangle(r.Left, r.Top, r.Width, r.Height);
        var destino = _destino();
        Decir(destino.Equipo is null ? destino.Motivo ?? TextosDeZona.SinEquipo : TextosDeZona.Invitacion(destino.Equipo), destino.Equipo is null ? Aviso : Acento);
        _esconderEn = DateTime.MaxValue;
        _arrastreEncima = false;
        Show();
        PunteroDeWindows.Reponer(x, y); // para que el arrastre vea la tarjeta sin mover el mouse (PA0.7)
    }

    private void Esconder()
    {
        Hide();
        _esconderEn = DateTime.MaxValue;
        _arrastreEncima = false;
    }

    private void Decir(string texto, Color color)
    {
        _texto = texto;
        _color = color;
        Invalidate();
    }

    private static string[]? Rutas(IDataObject? datos) =>
        datos is not null && datos.GetDataPresent(DataFormats.FileDrop) ? datos.GetData(DataFormats.FileDrop) as string[] : null;

    private void AlEntrar(object? sender, DragEventArgs e)
    {
        _arrastreEncima = true;
        _esconderEn = DateTime.MaxValue;
        var rutas = Rutas(e.Data);
        var destino = _destino();
        if (rutas is null || rutas.Length == 0)
        {
            e.Effect = DragDropEffects.None;
            Decir(TextosDeZona.NoSePuede, Aviso); // texto, una pestaña, un archivo de dentro de un .zip (RF-A1.5)
        }
        else if (destino.Equipo is null)
        {
            e.Effect = DragDropEffects.None;
            Decir(destino.Motivo ?? TextosDeZona.SinEquipo, Aviso); // RF-A1.6
        }
        else
        {
            e.Effect = DragDropEffects.Copy;
            Decir(TextosDeZona.Acepta(rutas.Length, rutas.Any(Directory.Exists), destino.Equipo), Acento); // RF-A1.2
        }
    }

    private void AlPasar(object? sender, DragEventArgs e) =>
        e.Effect = Rutas(e.Data) is { Length: > 0 } && _destino().Equipo is not null ? DragDropEffects.Copy : DragDropEffects.None;

    private void AlSoltar(object? sender, DragEventArgs e)
    {
        var rutas = Rutas(e.Data);
        Esconder();
        if (rutas is { Length: > 0 } && _destino().Equipo is not null)
        {
            Soltado?.Invoke(rutas); // RF-A1.3
        }
    }

    private void AlSalir(object? sender, EventArgs e)
    {
        _arrastreEncima = false;
        _esconderEn = DateTime.UtcNow.AddMilliseconds(300); // RF-A1.4
    }
}
