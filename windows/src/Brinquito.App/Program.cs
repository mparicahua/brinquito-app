namespace Brinquito.App;

/// <summary>
/// Punto de entrada. Por ahora solo muestra el icono en el área de notificación con "Salir";
/// en las fases siguientes aquí se crean los adaptadores y se conectan con el núcleo (ADR 0004).
/// </summary>
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        using var menu = new ContextMenuStrip();
        using var icon = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = "Brinquito (en construcción)",
            ContextMenuStrip = menu,
            Visible = true,
        };
        menu.Items.Add("Salir", image: null, (_, _) => Application.Exit());

        Application.Run();
        icon.Visible = false;
    }
}
