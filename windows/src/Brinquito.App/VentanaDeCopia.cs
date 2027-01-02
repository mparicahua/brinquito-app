using Brinquito.Core.Archivos;

namespace Brinquito.App;

/// <summary>
/// Ventana chica, cerca del icono, con el avance de la copia y el botón Cancelar (RF-A4.1, RF-A4.3). Aparece solo si
/// la copia dura más de 1 s (RF-A4.2) y no toma el foco.
/// </summary>
internal sealed class VentanaDeCopia : Form
{
    private static readonly TimeSpan Retraso = TimeSpan.FromSeconds(1);

    private readonly ColaDeCopias _cola;
    private readonly Label _archivo = new() { AutoSize = false, Dock = DockStyle.Top, Height = 24, AutoEllipsis = true };
    private readonly ProgressBar _barra = new() { Dock = DockStyle.Top, Height = 18, Maximum = 1000 };
    private readonly Label _detalle = new() { AutoSize = false, Dock = DockStyle.Top, Height = 40, AutoEllipsis = true };
    private readonly Button _cancelar = new() { Text = "Cancelar", Dock = DockStyle.Right, Width = 100 };
    private readonly System.Windows.Forms.Timer _reloj = new() { Interval = 250 };
    private DateTime _empezo = DateTime.MaxValue;

    public VentanaDeCopia(ColaDeCopias cola)
    {
        _cola = cola;
        Text = "Brinquito: mandando archivos";
        FormBorderStyle = FormBorderStyle.FixedToolWindow;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(380, 130);
        Padding = new Padding(12, 10, 12, 10);
        Font = new Font("Segoe UI", 9.5f);
        var abajo = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 6, 0, 0) };
        abajo.Controls.Add(_cancelar);
        Controls.Add(abajo);
        Controls.Add(_detalle);
        Controls.Add(_barra);
        Controls.Add(_archivo);
        _cancelar.Click += (_, _) =>
        {
            _cancelar.Enabled = false;
            _cancelar.Text = "Cancelando…";
            _cola.Cancelar();
        };
        _reloj.Tick += (_, _) => Actualizar();
        FormClosing += (_, e) =>
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true; // cerrar con la X solo la esconde; para parar está Cancelar
                Hide();
            }
        };
    }

    protected override bool ShowWithoutActivation => true;

    /// <summary>Empezó un envío: la ventana aparecerá si dura más de 1 s.</summary>
    public void Empezo()
    {
        _empezo = DateTime.UtcNow;
        _cancelar.Enabled = true;
        _cancelar.Text = "Cancelar";
        _reloj.Start();
    }

    /// <summary>Terminó: se esconde.</summary>
    public void Termino()
    {
        if (_cola.Ocupada || _cola.EnEspera > 0)
        {
            return; // sigue el siguiente de la cola
        }

        _reloj.Stop();
        _empezo = DateTime.MaxValue;
        Hide();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _reloj.Dispose();
        }

        base.Dispose(disposing);
    }

    private void Actualizar()
    {
        if (_cola.AvanceActual is not { } avance)
        {
            return;
        }

        _archivo.Text = avance.Archivo;
        _barra.Value = (int)(avance.Fraccion * _barra.Maximum);
        _detalle.Text = avance.Detalle() + (_cola.EnEspera > 0 ? $"\nY {_cola.EnEspera} envío(s) más esperando." : string.Empty);
        if (!Visible && DateTime.UtcNow - _empezo >= Retraso)
        {
            var area = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1280, 720);
            Location = new Point(area.Right - Width - 12, area.Bottom - Height - 12);
            Show();
        }
    }
}
