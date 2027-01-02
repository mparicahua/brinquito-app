using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using Brinquito.Adb;
using Brinquito.Core.Archivos;
using Brinquito.Core.Equipos;
using Brinquito.Core.Localhost;
using Brinquito.Core.Logica;
using Brinquito.Core.Modelo;
using Brinquito.Core.Puertos;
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
    private readonly ToolStripMenuItem _equipos = new("Equipos");
    private readonly ToolStripMenuItem _localhost = new("Compartir localhost");
    private readonly ToolStripMenuItem _borde = new("Borde de salto");
    private readonly BordesPorEquipo _bordes;
    private readonly PuertosLocales _puertosLocales = new();
    private readonly CompartirLocalhost _compartir;
    private readonly WindowsInput _entrada;
    private readonly WindowsMouse _mouse;
    private readonly WindowsDesktop _escritorio;
    private readonly WindowsClipboard _portapapeles;
    private readonly BrinquitoController _controlador;
    private readonly ColaDeCopias _archivos;
    private readonly VentanaZonaDeSoltar _zona;
    private readonly VentanaDeCopia _ventanaDeCopia;
    private readonly CancellationTokenSource _parar = new();
    private readonly VigiaDeInterfaz _vigiaDeInterfaz = new(TimeProvider.System);
    private readonly Task _conexion;
    private readonly Task _copias;
    private readonly Task _vigilancia;
    private ConnectionSupervisor? _supervisor;
    private int _cerrado;
    private EstadoDeConexion _ultimo = new(EstadoConexion.SinDispositivo, "Iniciando...");

    public TrayApp()
    {
        _interfaz = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
        Registro.Escribir($"Brinquito {Version()} inicia.");

        _bordes = new BordesPorEquipo(_ajustes.Borde, _ajustes.BordePorEquipo);
        _compartir = new CompartirLocalhost(new AdbReenvios(), TimeProvider.System, Registro.Escribir);
        _compartir.PonerPuertos(_ajustes.Puertos.Where(p => p.Compartido).Select(p => p.Numero));
        _compartir.EstadosCambiados += () => _interfaz.Post(_ => MostrarLocalhost(), null);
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

        // Hito 4: archivos de la PC al celular, por una conexión de ADB aparte del agente (specs/hito4-archivos.md §2.1).
        var freno = new FrenoDeCopia(
            TimeProvider.System,
            () => _controlador.ModoSinEsperar == DeviceMode.OnDevice,
            () => _supervisor?.SesionActual?.Latido.UltimaIdaYVuelta);
        _archivos = new ColaDeCopias(new AdbArchivos(), ArchivosLocales.Abrir, freno, TimeProvider.System, Registro.Escribir);
        _ventanaDeCopia = new VentanaDeCopia(_archivos);
        _archivos.Empezo += _ => _interfaz.Post(_ => _ventanaDeCopia.Empezo(), null);
        _archivos.Termino += resultado => _interfaz.Post(_ => TerminoLaCopia(resultado), null);
        _zona = new VentanaZonaDeSoltar(
            new VigiaDeArrastre(_escritorio, TimeProvider.System),
            _escritorio,
            () => _controlador.ModoSinEsperar != DeviceMode.OnDevice, // cada 30 ms en el hilo de la interfaz: sin candado
            () => _controlador.BordeSinEsperar,
            Destino,
            _vigiaDeInterfaz,
            Registro.Escribir);
        _zona.Soltado += Mandar;
        _interfaz.Post(_ => EmpezarZona(), null); // ya con el bucle de mensajes andando

        _conexion = Task.Run(() => ConectarAsync(_parar.Token));
        _copias = Task.Run(() => _archivos.EjecutarAsync(_parar.Token));
        _vigilancia = Task.Run(() => VigilarInterfazAsync(_parar.Token));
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
            EsperarSinFallar(_vigilancia);
            EsperarSinFallar(_copias); // una copia a medias se corta; su temporal se borra en la próxima (RF-A4.3)
            _zona.Dispose();
            _ventanaDeCopia.Dispose();
            QuitarReenviosPropios(); // RF-E4.6: después de parar, para que la revisión no los vuelva a crear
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

    private static void EsperarSinFallar(Task tarea)
    {
        try
        {
            tarea.Wait(TimeSpan.FromSeconds(2));
        }
        catch (AggregateException)
        {
            // cancelada al salir: no hay nada que hacer
        }
    }

    private void EmpezarZona()
    {
        try
        {
            _zona.Empezar();
            Registro.Escribir("Tarjeta del borde lista.");
        }
#pragma warning disable CA1031 // Sin la tarjeta queda "Mandar archivos…" en el menú; lo demás sigue igual.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            Registro.Escribir("No pude preparar la tarjeta del borde: " + ex);
        }
    }

    /// <summary>
    /// Cada segundo le manda un latido al hilo de la interfaz y anota en el registro si tarda más de 3 s en
    /// contestar: ese hilo recibe el mouse y el teclado y abre el menú del icono.
    /// </summary>
    private async Task VigilarInterfazAsync(CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested)
            {
                await Task.Delay(TimeSpan.FromSeconds(1), ct).ConfigureAwait(false);
                var (mandarLatido, aviso) = _vigiaDeInterfaz.Revisar();
                if (aviso is not null)
                {
                    Registro.Escribir(aviso);
                }

                if (mandarLatido)
                {
                    _interfaz.Post(
                        _ =>
                        {
                            if (_vigiaDeInterfaz.Latido() is { } volvio)
                            {
                                Registro.Escribir(volvio);
                            }
                        },
                        null);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // al salir
        }
    }

    /// <summary>A qué equipo irían los archivos ahora (el activo del hito E), o por qué no se puede (RF-A1.6).</summary>
    private DestinoDeArchivos Destino()
    {
        if (_controlador.ModoSinEsperar == DeviceMode.Paused)
        {
            return new DestinoDeArchivos(null, TextosDeZona.EnPausa);
        }

        return EquipoActivo() is { } equipo ? new DestinoDeArchivos(equipo.Nombre, null) : new DestinoDeArchivos(null, TextosDeZona.SinEquipo);
    }

    private DeviceInfo? EquipoActivo() =>
        _supervisor is { SerialActivo: { } serial } supervisor
            ? supervisor.Equipos.FirstOrDefault(e => e.Serial == serial && e.State == DeviceState.Ready)
            : null;

    /// <summary>Lee del disco lo soltado o elegido y lo pone en la cola (RF-A1.3, RF-A2, RF-A6.2).</summary>
    private void Mandar(string[] rutas)
    {
        if (EquipoActivo() is not { } equipo)
        {
            _icono.ShowBalloonTip(4000, "Brinquito", TextosDeZona.SinEquipo + ".", ToolTipIcon.Warning);
            return;
        }

        _ = Task.Run(() =>
        {
            var (elementos, noLeidos) = ArchivosLocales.Leer(rutas);
            _archivos.Encolar(new PedidoDeCopia(equipo.Serial, equipo.Nombre, elementos, noLeidos));
        });
    }

    private void ElegirYMandar()
    {
        using var dialogo = new OpenFileDialog
        {
            Title = "Mandar archivos al celular",
            Multiselect = true,
            CheckFileExists = true,
        };
        if (dialogo.ShowDialog() == DialogResult.OK && dialogo.FileNames.Length > 0)
        {
            Mandar(dialogo.FileNames);
        }
    }

    /// <summary>Aviso de Windows al terminar (RF-A4.4, RF-A4.5).</summary>
    private void TerminoLaCopia(ResultadoDeCopia resultado)
    {
        _ventanaDeCopia.Termino();
        var texto = resultado.Texto();
        Registro.Escribir("archivos: " + (resultado.TodoBien ? $"llegaron {resultado.Llegaron.Count}." : texto));
        _icono.ShowBalloonTip(5000, "Brinquito", Recortar(texto, 250), resultado.TodoBien ? ToolTipIcon.Info : ToolTipIcon.Warning);
    }

    private void QuitarReenviosPropios()
    {
        using var limite = new CancellationTokenSource(TimeSpan.FromSeconds(1));
        try
        {
            _compartir.QuitarLosPropiosAsync(limite.Token).Wait(TimeSpan.FromSeconds(1.5));
        }
        catch (AggregateException e)
        {
            Registro.Escribir("localhost: no pude quitar los puertos al salir: " + e.InnerException?.Message);
        }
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
        var supervisor = new ConnectionSupervisor(dispositivos, _controlador, TimeProvider.System, _bordes);
        supervisor.Recordar(_ajustes.EquipoRecordado, _ajustes.NombreDelRecordado);
        supervisor.EstadoCambiado += Avisar;
        supervisor.EquiposCambiados += equipos =>
        {
            _compartir.PonerEquipos(equipos); // pregunta 1: los puertos van a todos los equipos conectados
            _interfaz.Post(_ => MostrarEquipos(), null);
        };
        _supervisor = supervisor;
        await Task.WhenAll(supervisor.EjecutarAsync(ct), _compartir.EjecutarAsync(ct)).ConfigureAwait(false);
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
        _vigiaDeInterfaz.Paso = "icono: mostrar estado";
        var modo = _controlador.Modo;
        (_icono.Icon, var resumen) = (modo, _ultimo.Estado) switch
        {
            (DeviceMode.OnDevice, _) => (Iconos.EnDispositivo, "El mouse y el teclado están en el celular. Ctrl derecho para volver."),
            (DeviceMode.Paused, _) => (Iconos.Pausado, "Pausado: el mouse no salta al celular."),
            (DeviceMode.Ready, _) => (Iconos.Listo, _ultimo.Mensaje),
            (_, EstadoConexion.Error or EstadoConexion.NoAutorizado or EstadoConexion.AndroidAntiguo) => (Iconos.Error, _ultimo.Mensaje),
            _ => (Iconos.SinDispositivo, _ultimo.Mensaje),
        };
        if (_supervisor is { SerialActivo: { } activo } supervisor && modo != DeviceMode.NoDevice)
        {
            resumen += MenuDeEquipos.Otros(supervisor.Equipos, activo); // RF-E1.7
        }

        _icono.Text = Recortar("Brinquito: " + resumen, 127);
        _estado.Text = Recortar(resumen, 120);
        _pausar.Text = modo == DeviceMode.Paused ? "Reanudar" : "Pausar";
        _pausar.Enabled = modo != DeviceMode.NoDevice;
        _vigiaDeInterfaz.Paso = "libre";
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

        foreach (var (nombre, valor) in new[] { ("Derecho", JumpEdge.Right), ("Izquierdo", JumpEdge.Left), ("Arriba", JumpEdge.Top), ("Abajo", JumpEdge.Bottom) })
        {
            var item = new ToolStripMenuItem(nombre) { Checked = _ajustes.Borde == valor, Tag = valor }; // el controlador se crea después del menú
            item.Click += (_, _) =>
            {
                _controlador.Borde = valor;
                if (_supervisor?.SerialActivo is { } serial)
                {
                    _bordes.Poner(serial, valor); // RF-E3.1: el borde es de este equipo
                    _ajustes.BordePorEquipo = new Dictionary<string, JumpEdge>(_bordes.Todos);
                }
                else
                {
                    _bordes.PorDefecto = valor; // RF-E3.2: sin equipo, es el de los equipos nuevos
                    _ajustes.Borde = valor;
                }

                _ajustes.Guardar();
                MostrarBorde();
            };
            _borde.DropDownItems.Add(item);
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

        // RF-A2 (decidido por Mharco, pregunta 4): además del arrastre al borde.
        var mandarArchivos = new ToolStripMenuItem("Mandar archivos…");
        mandarArchivos.Click += (_, _) => ElegirYMandar();

        var salir = new ToolStripMenuItem("Salir");
        salir.Click += (_, _) => ExitThread();

        _equipos.DropDownItems.Add(new ToolStripMenuItem("Ningún equipo conectado") { Enabled = false });
        _localhost.DropDownOpening += (_, _) => MostrarLocalhost();
        menu.Opening += (_, _) =>
        {
            MostrarEquipos();
            MostrarLocalhost();
            MostrarBorde();
        };
        MostrarLocalhost();

        menu.Opening += (_, _) =>
        {
            _vigiaDeInterfaz.Paso = "menú: abrir";
            Registro.Escribir("Menú abierto.");
            mandarArchivos.Enabled = EquipoActivo() is not null;
            _vigiaDeInterfaz.Paso = "libre";
        };
        menu.Items.AddRange([_equipos, _localhost, mandarArchivos, new ToolStripSeparator(), _borde, velocidad, portapapeles, _avisoPortapapeles, _pausar, new ToolStripSeparator(), medicion, registro, new ToolStripSeparator(), salir]);
        return menu;
    }

    /// <summary>Submenú Equipos (RF-E1): uno por equipo, check en el activo; un clic cambia de equipo (RF-E2).</summary>
    private void MostrarEquipos()
    {
        var supervisor = _supervisor;
        var lineas = MenuDeEquipos.Lineas(supervisor?.Equipos ?? [], supervisor?.SerialActivo);
        _equipos.DropDownItems.Clear();
        foreach (var linea in lineas)
        {
            var item = new ToolStripMenuItem(linea.Texto) { Enabled = linea.Habilitada, Checked = linea.Marcada };
            if (linea.Serial is { } serial && linea.Habilitada)
            {
                item.Click += (_, _) => ElegirEquipo(serial);
            }

            _equipos.DropDownItems.Add(item);
        }
    }

    private void ElegirEquipo(string serial)
    {
        if (_supervisor is not { } supervisor)
        {
            return;
        }

        supervisor.CambiarEquipo(serial);
        _ajustes.EquipoRecordado = serial;
        _ajustes.NombreDelRecordado = supervisor.NombreDelRecordado;
        _ajustes.Guardar();
        Registro.Escribir("Equipo elegido: " + _ajustes.NombreDelRecordado);
        MostrarEquipos();
    }

    /// <summary>"Borde de salto (POCO F5 Pro)" y el check del borde que se está usando (RF-E3.3).</summary>
    private void MostrarBorde()
    {
        var activo = _supervisor?.Estado.Dispositivo is { } d && _supervisor.SerialActivo == d.Serial ? d.Nombre : null;
        _borde.Text = activo is null ? "Borde de salto" : $"Borde de salto ({activo})";
        foreach (ToolStripMenuItem item in _borde.DropDownItems)
        {
            item.Checked = item.Tag is JumpEdge valor && valor == _controlador.Borde;
        }
    }

    /// <summary>Submenú Compartir localhost (RF-E4.1): puertos con check, avisos, agregar y quitar.</summary>
    private void MostrarLocalhost()
    {
        _localhost.DropDownItems.Clear();
        var estados = _compartir.Estados.ToDictionary(e => e.Puerto);
        foreach (var guardado in _ajustes.Puertos)
        {
            var estado = estados.GetValueOrDefault(guardado.Numero);
            var escucha = guardado.Compartido ? _puertosLocales.Escucha(guardado.Numero) : EscuchaEnPc.Si;
            var item = new ToolStripMenuItem(CompartirLocalhost.TextoDelMenu(guardado.Numero, guardado.Compartido, estado, escucha))
            {
                Checked = guardado.Compartido,
            };
            item.Click += (_, _) =>
            {
                guardado.Compartido = !guardado.Compartido; // RF-E4.3: se queda en la lista
                GuardarPuertos();
            };
            _localhost.DropDownItems.Add(item);
            foreach (var aviso in guardado.Compartido && estado is not null ? estado.Avisos : [])
            {
                _localhost.DropDownItems.Add(new ToolStripMenuItem("   " + Recortar(aviso, 100)) { Enabled = false });
            }
        }

        if (_ajustes.Puertos.Count > 0)
        {
            _localhost.DropDownItems.Add(new ToolStripSeparator());
        }

        var agregar = new ToolStripMenuItem("Agregar puerto…");
        agregar.Click += (_, _) => AgregarPuerto();
        _localhost.DropDownItems.Add(agregar);

        var quitar = new ToolStripMenuItem("Quitar puerto") { Enabled = _ajustes.Puertos.Count > 0 };
        foreach (var guardado in _ajustes.Puertos)
        {
            var item = new ToolStripMenuItem($"localhost:{guardado.Numero}");
            item.Click += (_, _) =>
            {
                _ajustes.Puertos.Remove(guardado);
                GuardarPuertos();
            };
            quitar.DropDownItems.Add(item);
        }

        _localhost.DropDownItems.Add(quitar);
    }

    private void AgregarPuerto()
    {
        using var ventana = new VentanaDePuerto();
        if (ventana.ShowDialog() != DialogResult.OK)
        {
            return;
        }

        var existente = _ajustes.Puertos.Find(p => p.Numero == ventana.Puerto);
        if (existente is null)
        {
            _ajustes.Puertos.Add(new PuertoGuardado { Numero = ventana.Puerto, Compartido = true });
        }
        else
        {
            existente.Compartido = true;
        }

        GuardarPuertos();
    }

    private void GuardarPuertos()
    {
        _ajustes.Guardar();
        _compartir.PonerPuertos(_ajustes.Puertos.Where(p => p.Compartido).Select(p => p.Numero));
        MostrarLocalhost();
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
