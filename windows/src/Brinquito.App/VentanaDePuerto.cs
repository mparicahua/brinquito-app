using Brinquito.Core.Localhost;

namespace Brinquito.App;

/// <summary>La ventanita de "Agregar puerto…" (RF-E4.1).</summary>
internal sealed class VentanaDePuerto : Form
{
    private readonly TextBox _numero = new() { Width = 120 };
    private readonly Label _error = new() { AutoSize = true, ForeColor = Color.Firebrick };

    public VentanaDePuerto()
    {
        Text = "Brinquito: compartir localhost";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterScreen;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        TopMost = true;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(12);

        var aceptar = new Button { Text = "Compartir", DialogResult = DialogResult.None, AutoSize = true };
        var cancelar = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel, AutoSize = true };
        aceptar.Click += (_, _) => Aceptar();
        AcceptButton = aceptar;
        CancelButton = cancelar;

        var botones = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight, Margin = new Padding(0, 8, 0, 0) };
        botones.Controls.AddRange([aceptar, cancelar]);
        var panel = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown, Dock = DockStyle.Fill };
        panel.Controls.AddRange(
        [
            new Label { Text = "Puerto de la PC que quieres abrir en tus equipos como localhost:", AutoSize = true },
            new Label { Text = "Por ejemplo, 5500 para Live Server.", AutoSize = true, ForeColor = SystemColors.GrayText },
            _numero,
            _error,
            botones,
        ]);
        Controls.Add(panel);
    }

    /// <summary>El puerto escrito, si el usuario aceptó.</summary>
    public int Puerto { get; private set; }

    private void Aceptar()
    {
        var error = PuertosCompartidos.Validar(_numero.Text, out var puerto);
        if (error is not null)
        {
            _error.Text = error;
            _numero.Focus();
            return;
        }

        Puerto = puerto;
        DialogResult = DialogResult.OK;
    }
}
