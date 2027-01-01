# Prueba TA0.4 del hito 4 (archivos): ¿el Explorador acepta una tarjeta que aparece
# en el borde, debajo del puntero, mientras se arrastra un archivo?
#
# No instala nada ni cambia ajustes: muestra una tarjeta "Soltar aquí" en el borde
# derecho y escribe en esta consola lo que pasa. No copia ningún archivo.
#
# Uso (en una ventana de PowerShell, desde la carpeta del repositorio):
#   powershell -STA -ExecutionPolicy Bypass -File docs\prototipos\zona-de-soltar.ps1
#   powershell -STA -ExecutionPolicy Bypass -File docs\prototipos\zona-de-soltar.ps1 -SinSetCursorPos
# Para terminar, cierra la ventana de PowerShell.

param([switch]$SinSetCursorPos)

Add-Type -ReferencedAssemblies System.Windows.Forms, System.Drawing -TypeDefinition @'
using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

public class TarjetaDePrueba : Form
{
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vKey);
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);

    const int EsperaEnBordeMs = 300;
    readonly bool usarSetCursorPos;
    readonly Timer reloj = new Timer();
    int msEnBorde;
    DateTime mostradaEn;
    DateTime ocultarEn = DateTime.MaxValue;
    string mensaje = "Soltar aquí para mandar al celular";

    public TarjetaDePrueba(bool usarSetCursorPos)
    {
        this.usarSetCursorPos = usarSetCursorPos;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        ShowInTaskbar = false;
        Size = new Size(260, 120);
        BackColor = Color.FromArgb(28, 28, 28);
        Font = new Font("Segoe UI", 11f);
        AllowDrop = true;
        DragEnter += AlEntrar;
        DragOver += AlPasar;
        DragDrop += AlSoltar;
        DragLeave += AlSalir;
        reloj.Interval = 30;
        reloj.Tick += AlTic;
        reloj.Start();
    }

    protected override bool ShowWithoutActivation { get { return true; } }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            cp.ExStyle |= 0x08000000 | 0x00000080; // WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW
            return cp;
        }
    }

    protected override void SetVisibleCore(bool value)
    {
        // Arranca escondida: la tarjeta solo aparece al empujar contra el borde.
        if (!IsHandleCreated) { CreateHandle(); value = false; }
        base.SetVisibleCore(value);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Rectangle r = ClientRectangle;
        r.Inflate(-12, -12);
        TextRenderer.DrawText(e.Graphics, mensaje, Font, r, Color.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
    }

    void Decir(string texto, string enConsola)
    {
        mensaje = texto;
        Invalidate();
        Console.WriteLine(DateTime.Now.ToString("HH:mm:ss.fff") + "  " + enConsola);
    }

    void AlTic(object sender, EventArgs e)
    {
        Point p = Cursor.Position;
        Rectangle escritorio = SystemInformation.VirtualScreen;
        bool botonAbajo = (GetAsyncKeyState(0x01) & 0x8000) != 0;
        bool enBorde = p.X >= escritorio.Right - 1;

        if (!Visible)
        {
            msEnBorde = (botonAbajo && enBorde) ? msEnBorde + reloj.Interval : 0;
            if (msEnBorde >= EsperaEnBordeMs) Mostrar(p, escritorio);
            return;
        }

        if (!botonAbajo && ocultarEn == DateTime.MaxValue) ocultarEn = DateTime.Now.AddSeconds(2);
        if (DateTime.Now >= ocultarEn)
        {
            Hide();
            ocultarEn = DateTime.MaxValue;
            msEnBorde = 0;
            Console.WriteLine(DateTime.Now.ToString("HH:mm:ss.fff") + "  Tarjeta escondida.");
        }
    }

    void Mostrar(Point p, Rectangle escritorio)
    {
        Location = new Point(escritorio.Right - Width, Math.Max(escritorio.Top, p.Y - Height / 2));
        mensaje = "Soltar aquí para mandar al celular";
        mostradaEn = DateTime.Now;
        ocultarEn = DateTime.MaxValue;
        Show();
        Console.WriteLine(DateTime.Now.ToString("HH:mm:ss.fff") + "  Tarjeta visible (puntero en " + p.X + ", " + p.Y + ").");
        if (usarSetCursorPos)
        {
            SetCursorPos(p.X, p.Y);
            Console.WriteLine(DateTime.Now.ToString("HH:mm:ss.fff") + "  SetCursorPos en el mismo punto.");
        }
    }

    double MsDesdeQueSeMostro() { return Math.Round((DateTime.Now - mostradaEn).TotalMilliseconds); }

    void AlEntrar(object sender, DragEventArgs e)
    {
        ocultarEn = DateTime.MaxValue;
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            string[] rutas = (string[])e.Data.GetData(DataFormats.FileDrop);
            e.Effect = DragDropEffects.Copy;
            Decir("Soltar para mandar " + rutas.Length + " archivo(s)",
                "DragEnter a los " + MsDesdeQueSeMostro() + " ms: " + rutas.Length + " archivo(s). OK.");
        }
        else
        {
            e.Effect = DragDropEffects.None;
            Decir("Esto no se puede mandar todavía",
                "DragEnter a los " + MsDesdeQueSeMostro() + " ms, pero no son archivos. Formatos: " + string.Join(", ", e.Data.GetFormats()));
        }
    }

    void AlPasar(object sender, DragEventArgs e)
    {
        e.Effect = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
    }

    void AlSoltar(object sender, DragEventArgs e)
    {
        string[] rutas = (string[])e.Data.GetData(DataFormats.FileDrop);
        string[] nombres = new string[rutas.Length];
        for (int i = 0; i < rutas.Length; i++)
        {
            nombres[i] = Path.GetFileName(rutas[i].TrimEnd('\\')) + (Directory.Exists(rutas[i]) ? " (carpeta)" : "");
        }
        Decir("Recibido: " + rutas.Length + " archivo(s)", "Soltaste: " + string.Join(", ", nombres));
        ocultarEn = DateTime.Now.AddSeconds(3);
    }

    void AlSalir(object sender, EventArgs e)
    {
        Console.WriteLine(DateTime.Now.ToString("HH:mm:ss.fff") + "  DragLeave.");
        ocultarEn = DateTime.Now.AddMilliseconds(300);
    }
}
'@

[System.Windows.Forms.Application]::EnableVisualStyles()
if ($SinSetCursorPos) { $modo = 'SIN SetCursorPos' } else { $modo = 'con SetCursorPos' }
Write-Host "Prueba de la zona de soltar ($modo)."
Write-Host "Arrastra un archivo del Explorador hasta el borde derecho y quédate quieto ahí con el botón presionado."
Write-Host "Para terminar, cierra esta ventana."
[System.Windows.Forms.Application]::Run((New-Object TarjetaDePrueba (-not $SinSetCursorPos)))
