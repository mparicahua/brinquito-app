namespace Brinquito.App;

/// <summary>Punto de entrada: una sola instancia, con el icono en el área de notificación (RF-8).</summary>
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using var unica = new Mutex(initiallyOwned: true, @"Local\Brinquito.App", out var primera);
        if (!primera)
        {
            MessageBox.Show("Brinquito ya está abierto: búscalo en el área de notificación.", "Brinquito", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => Registro.Escribir("Error: " + e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Registro.Escribir("Error fatal: " + e.ExceptionObject);

        using var app = new TrayApp();
        Application.Run(app);
    }
}
