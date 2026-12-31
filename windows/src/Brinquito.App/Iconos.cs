using System.Drawing.Drawing2D;

namespace Brinquito.App;

/// <summary>Iconos de la bandeja, dibujados al iniciar: un círculo del color del estado (RF-8.1).</summary>
internal static class Iconos
{
    public static Icon SinDispositivo { get; } = Circulo(Color.FromArgb(140, 140, 140));

    public static Icon Listo { get; } = Circulo(Color.FromArgb(61, 217, 193));

    public static Icon EnDispositivo { get; } = Circulo(Color.FromArgb(52, 120, 246), conPunto: true);

    public static Icon Pausado { get; } = Circulo(Color.FromArgb(240, 180, 40));

    public static Icon Error { get; } = Circulo(Color.FromArgb(220, 70, 60));

    private static Icon Circulo(Color color, bool conPunto = false)
    {
        using var imagen = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(imagen))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var pincel = new SolidBrush(color);
            g.FillEllipse(pincel, 3, 3, 26, 26);
            if (conPunto)
            {
                g.FillEllipse(Brushes.White, 11, 11, 10, 10);
            }
        }

        // Son cinco iconos que viven lo mismo que la app: su handle no se libera a propósito.
        return Icon.FromHandle(imagen.GetHicon());
    }
}
