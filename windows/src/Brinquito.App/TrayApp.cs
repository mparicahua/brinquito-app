using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using Brinquito.Adb;
using Brinquito.Core.Logica;
using Brinquito.Core.Modelo;
using Brinquito.Core.Sesion;
using Brinquito.Windows;

namespace Brinquito.App;

/// <summary>
/// Raíz de composición (ADR 0004) y bandeja (RF-8): crea los adaptadores y el núcleo, los conecta y muestra el
/// estado en un icono con su menú. Toda la lógica vive en el núcleo; aquí solo se arma y se muestra.
/// </summary>
internal sealed class TrayApp : ApplicationContext
{
    private const string RecursoAgente = "brinquito-agente.jar";

    private readonly Ajustes _ajustes = Ajustes.Cargar();
    private readonly SynchronizationContext _interfaz;
    private readonly NotifyIcon _icono;
    private readonly ToolStripMenuItem _estado = new() { Enabled = false };
    private readonly ToolStripMenuItem _pausar = new("Pausar");
    private readonly ToolStripMenuItem _avisoPortapapeles = new() { Enabled = false, Visible = false };
    private readonly WindowsInput _entrada;
    private readonly WindowsMouse _mouse;
    private readonly WindowsDesktop _escritorio;
    private readonly WindowsClipboard _portapapeles;
    private readonly BrinquitoController _controlador;
    private readonly CancellationTokenSource _parar = new();
    private readonly Task _conexion;
    private ConnectionSupervisor? _supervisor;
    private int _cerrado;
    private EstadoDeConexion _ultimo = new(EstadoConexion.SinDispositivo, "Iniciando...");

    public TrayApp()
    {
        _interfaz = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
        Registro.Escribir($"Brinquito {Version()} inicia.");

        _icono = new NotifyIcon { Icon = Iconos.SinDispositivo, Text = "Brinquito", Visible = true, ContextMenuStrip = Menu() };
        var teclado = new KeyRouter();
        _entrada = new WindowsInput(TimeProvider.System, teclado);
        _mouse = new WindowsMouse();
        _escritorio = new WindowsDesktop();
        _portapapeles = new WindowsClipboard();
        _controlador = new BrinquitoController(_entrada, _mouse, _escritorio, TimeProvider.System, teclado, _portapapeles)
        {
            Borde = _ajustes.Borde,
            Velocidad = _ajustes.Velocidad,
        };
        _controlador.Portapapeles.Activo = _ajustes.CompartirPortapapeles;
        _controlador.ModoCambiado += modo => _interfaz.Post(_ => Mostrar(), null);

        // RF-15.3, RF-16, RF-17: lo que no pasó se dice en una frase en el menú. Nunca se registra el texto (RNF-8).
        _portapapeles.FalloAlEscribir += _controlador.Portapapeles.Avisar;
        _controlador.Portapapeles.AvisoCambiado += aviso =>
        {
            if (aviso is not null)
            {
                Registro.Escribir("Portapapeles: " + aviso);
            }

            _interfaz.Post(_ => MostrarAvisoDelPortapapeles(aviso), null);
        };

        _conexion = Task.Run(() => ConectarAsync(_parar.Token));
        Mostrar();
    }

    protected override void Dispose(bool disposing)
    {
        // "Salir" llama a ExitThread, que ya cierra el contexto, y después Program.Main lo vuelve a cerrar con su
        // using: la segunda vez no hace nada (antes fallaba al cancelar un CancellationTokenSource ya liberado).
        if (Interlocked.Exchange(ref _cerrado, 1) == 1)
        {
            return;
        }

        if (disposing)
        {
            Registro.Escribir("Brinquito se cierra.");
            _controlador.Dispose(); // primero: devuelve el mouse a la PC (RF-7.3)
            _parar.Cancel();
            _conexion.Wait(TimeSpan.FromSeconds(2));
            _entrada.Dispose();
            _mouse.Dispose();
            _escritorio.Dispose();
            _portapapeles.Dispose();
            _icono.Visible = false;
            _icono.Dispose();
            _parar.Dispose();
        }

        base.Dispose(disposing);
    }

    private static string Version() =>
        typeof(TrayApp).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "?";

    private async Task ConectarAsync(CancellationToken ct)
    {
        var adb = AdbLocator.DelSistema().Buscar(_ajustes.RutaAdb);
        if (adb is null)
        {
            Avisar(new EstadoDeConexion(EstadoConexion.Error, AdbLocator.ComoInstalar));
            return;
        }

        Registro.Escribir("adb: " + adb);
        using var jar = typeof(TrayApp).Assembly.GetManifestResourceStream(RecursoAgente);
        if (jar is null)
        {
            Avisar(new EstadoDeConexion(EstadoConexion.Error, "Esta compilación no trae el agente; descarga Brinquito del CI."));
            return;
        }

        var hash = Convert.ToHexString(await SHA256.HashDataAsync(jar, ct).ConfigureAwait(false));
        var dispositivos = new AdbDeviceManager(
            adb,
            () => typeof(TrayApp).Assembly.GetManifestResourceStream(RecursoAgente)!,
            hash,
            Registro.Escribir);
        _supervisor = new ConnectionSupervisor(dispositivos, _controlador, TimeProvider.System);
        _supervisor.EstadoCambiado += Avisar;
        await _supervisor.EjecutarAsync(ct).ConfigureAwait(false);
    }

    private void Avisar(EstadoDeConexion estado)
    {
        Registro.Escribir($"{estado.Estado}: {estado.Mensaje}");
        _interfaz.Post(
            _ =>
            {
                var antes = _ultimo.Estado;
                _ultimo = estado;
                Mostrar();
                if (estado.Estado != antes && estado.Estado is EstadoConexion.Conectado or EstadoConexion.Error or EstadoConexion.NoAutorizado)
                {
                    _icono.ShowBalloonTip(3000, "Brinquito", estado.Mensaje, estado.Estado == EstadoConexion.Conectado ? ToolTipIcon.Info : ToolTipIcon.Warning);
                }
            },
            null);
    }

    private void Mostrar()
    {
        var modo = _controlador.Modo;
        (_icono.Icon, var resumen) = (modo, _ultimo.Estado) switch
        {
            (DeviceMode.OnDevice, _) => (Iconos.EnDispositivo, "El mouse y el teclado están en el celular. Ctrl derecho para volver."),
            (DeviceMode.Paused, _) => (Iconos.Pausado, "Pausado: el mouse no salta al celular."),
            (DeviceMode.Ready, _) => (Iconos.Listo, _ultimo.Mensaje),
            (_, EstadoConexion.Error or EstadoConexion.NoAutorizado or EstadoConexion.AndroidAntiguo) => (Iconos.Error, _ultimo.Mensaje),
            _ => (Iconos.SinDispositivo, _ultimo.Mensaje),
        };
        _icono.Text = Recortar("Brinquito: " + resumen, 127);
        _estado.Text = Recortar(resumen, 120);
        _pausar.Text = modo == DeviceMode.Paused ? "Reanudar" : "Pausar";
        _pausar.Enabled = modo != DeviceMode.NoDevice;
    }

    private void MostrarAvisoDelPortapapeles(string? aviso)
    {
        _avisoPortapapeles.Text = aviso is null ? string.Empty : Recortar(aviso, 120);
        _avisoPortapapeles.Visible = aviso is not null;
    }

    private ContextMenuStrip Menu()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add(_estado);
        menu.Items.Add(new ToolStripSeparator());

        // RF-10.3: la distribución del celular tiene que ser la misma que la de Windows.
        var distribucion = new ToolStripMenuItem("Teclado de la PC: " + DistribucionDeTeclado.Actual()) { Enabled = false };
        var consejo = new ToolStripMenuItem("En el celular elige la misma en Ajustes, Teclado físico") { Enabled = false };
        menu.Opening += (_, _) => distribucion.Text = "Teclado de la PC: " + DistribucionDeTeclado.Actual();
        menu.Items.Add(distribucion);
        menu.Items.Add(consejo);
        menu.Items.Add(new ToolStripSeparator());

        var borde = new ToolStripMenuItem("Borde de salto");
        foreach (var (nombre, valor) in new[] { ("Derecho", JumpEdge.Right), ("Izquierdo", JumpEdge.Left), ("Arriba", JumpEdge.Top), ("Abajo", JumpEdge.Bottom) })
        {
            var item = new ToolStripMenuItem(nombre) { Checked = _ajustes.Borde == valor };
            item.Click += (_, _) =>
            {
                _controlador.Borde = valor;
                _ajustes.Borde = valor;
                _ajustes.Guardar();
                foreach (ToolStripMenuItem otro in borde.DropDownItems)
                {
                    otro.Checked = otro == item;
                }
            };
            borde.DropDownItems.Add(item);
        }

        var velocidad = new ToolStripMenuItem("Velocidad en el celular");
        foreach (var valor in new[] { 0.5, 0.75, 1, 1.5, 2, 3 })
        {
            var item = new ToolStripMenuItem(valor.ToString("0.##", CultureInfo.CurrentCulture) + "x") { Checked = Math.Abs(_ajustes.Velocidad - valor) < 0.001 };
            item.Click += (_, _) =>
            {
                _controlador.Velocidad = valor;
                _ajustes.Velocidad = valor;
                _ajustes.Guardar();
                foreach (ToolStripMenuItem otro in velocidad.DropDownItems)
                {
                    otro.Checked = otro == item;
                }
            };
            velocidad.DropDownItems.Add(item);
        }

        // RF-16.4: compartir el portapapeles se puede apagar del todo.
        var portapapeles = new ToolStripMenuItem("Compartir portapapeles") { Checked = _ajustes.CompartirPortapapeles, CheckOnClick = true };
        portapapeles.CheckedChanged += (_, _) =>
        {
            _controlador.Portapapeles.Activo = portapapeles.Checked;
            _ajustes.CompartirPortapapeles = portapapeles.Checked;
            _ajustes.Guardar();
        };

        _pausar.Click += (_, _) =>
        {
            if (_controlador.Modo == DeviceMode.Paused)
            {
                _controlador.Reanudar();
            }
            else
            {
                _controlador.Pausar();
            }

            Mostrar();
        };

        var medicion = new ToolStripMenuItem("Ver medición (latencia y fluidez)");
        medicion.Click += (_, _) => MessageBox.Show(Medicion(), "Brinquito: medición", MessageBoxButtons.OK, MessageBoxIcon.Information);

        var registro = new ToolStripMenuItem("Abrir el registro");
        registro.Click += (_, _) =>
        {
            if (File.Exists(Registro.Archivo))
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Registro.Archivo) { UseShellExecute = true });
            }
        };

        var salir = new ToolStripMenuItem("Salir");
        salir.Click += (_, _) => ExitThread();

        menu.Items.AddRange([borde, velocidad, portapapeles, _avisoPortapapeles, _pausar, new ToolStripSeparator(), medicion, registro, new ToolStripSeparator(), salir]);
        return menu;
    }

    /// <summary>Números de la tabla P4 de docs/pruebas-hito1.md (T5.3).</summary>
    private string Medicion()
    {
        var sesion = _supervisor?.SesionActual;
        if (sesion is null)
        {
            return "No hay un celular conectado.";
        }

        static string Ms(TimeSpan t) => t.TotalMilliseconds.ToString("0.0", CultureInfo.CurrentCulture) + " ms";

        var texto = "Ida y vuelta del latido (PC → celular → PC):\n";
        texto += sesion.Latido.IdaYVuelta.Resumen() is { } l
            ? $"  mediana {Ms(l.Mediana)}, p95 {Ms(l.P95)}, máximo {Ms(l.Maximo)} ({sesion.Latido.IdaYVuelta.Cantidad} muestras)\n"
            : "  todavía sin muestras\n";
        texto += "\nTiempo entre envíos con el mouse en movimiento en el celular:\n";
        texto += sesion.IntervalosDeMovimiento.Resumen() is { } m
            ? $"  mediana {Ms(m.Mediana)}, p95 {Ms(m.P95)}, mayor hueco {Ms(m.Maximo)} ({sesion.IntervalosDeMovimiento.Cantidad} muestras)\n"
            : "  todavía sin muestras (mueve el mouse en el celular)\n";
        if (sesion.Listo is { } listo)
        {
            texto += $"\nAndroid {listo.Android}.";
        }

        return texto;
    }

    private static string Recortar(string texto, int maximo) => texto.Length <= maximo ? texto : texto[..(maximo - 1)] + "…";
}
