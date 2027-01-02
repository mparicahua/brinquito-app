using Brinquito.Core.Equipos;
using Brinquito.Core.Logica;
using Brinquito.Core.Modelo;
using Brinquito.Core.Puertos;

namespace Brinquito.Core.Sesion;

/// <summary>Estado de la conexión para el icono de la bandeja (RF-8.1).</summary>
public enum EstadoConexion
{
    SinDispositivo,
    NoAutorizado,
    AndroidAntiguo,
    Conectando,
    Conectado,
    Error,
}

/// <summary>Estado con una frase que explica qué pasa y qué hacer (RF-8.3).</summary>
public sealed record EstadoDeConexion(EstadoConexion Estado, string Mensaje, DeviceInfo? Dispositivo = null);

/// <summary>
/// Busca el dispositivo, lanza el agente, saluda y mantiene la conexión; si se corta, libera el mouse y vuelve a
/// empezar solo (RF-1, RF-7.5). Desde el hito E usa el equipo recordado o el que el usuario elige en el menú
/// Equipos, uno a la vez (RF-E2, ADR 0015), y publica la lista de equipos aunque haya sesión (RF-E1.8).
/// </summary>
public sealed class ConnectionSupervisor
{
    /// <summary>Espera entre intentos y entre búsquedas de dispositivos.</summary>
    public static readonly TimeSpan Espera = TimeSpan.FromSeconds(1);

    /// <summary>Tiempo máximo para el saludo con el agente (RF-1.4).</summary>
    public static readonly TimeSpan LimiteSaludo = TimeSpan.FromSeconds(3);

    private readonly IDeviceManager _dispositivos;
    private readonly BrinquitoController _controlador;
    private readonly TimeProvider _tiempo;
    private readonly BordesPorEquipo? _bordes;
    private readonly Lock _cerrojo = new();
    private readonly Dictionary<string, string> _nombres = [];
    private IReadOnlyList<DeviceInfo> _equipos = [];
    private CancellationTokenSource? _intento;
    private CancellationTokenSource? _pausa;
    private string? _serialEnCurso;
    private bool _cambioPedido;

    public ConnectionSupervisor(IDeviceManager dispositivos, BrinquitoController controlador, TimeProvider tiempo, BordesPorEquipo? bordes = null)
    {
        ArgumentNullException.ThrowIfNull(dispositivos);
        ArgumentNullException.ThrowIfNull(controlador);
        ArgumentNullException.ThrowIfNull(tiempo);
        _dispositivos = dispositivos;
        _controlador = controlador;
        _tiempo = tiempo;
        _bordes = bordes;
    }

    /// <summary>Cambió el estado. Puede avisarse desde cualquier hilo.</summary>
    public event Action<EstadoDeConexion>? EstadoCambiado;

    /// <summary>Cambió la lista de equipos (sin las entradas offline). Puede avisarse desde cualquier hilo.</summary>
    public event Action<IReadOnlyList<DeviceInfo>>? EquiposCambiados;

    public EstadoDeConexion Estado { get; private set; } =
        new(EstadoConexion.SinDispositivo, "Buscando el celular...");

    /// <summary>La sesión activa, para mostrar la latencia (T5.3).</summary>
    public AgentSession? SesionActual { get; private set; }

    /// <summary>La serie del equipo con el que hay sesión, o <c>null</c>.</summary>
    public string? SerialActivo { get; private set; }

    /// <summary>Los equipos que ve ADB, sin las entradas offline (RF-E1.5), en el orden de ADB.</summary>
    public IReadOnlyList<DeviceInfo> Equipos
    {
        get
        {
            lock (_cerrojo)
            {
                return _equipos;
            }
        }
    }

    /// <summary>La serie del último equipo elegido a mano (RF-E2.3), o <c>null</c>.</summary>
    public string? EquipoRecordado { get; private set; }

    /// <summary>El nombre del equipo recordado, para decir que no está conectado (RF-E2.5).</summary>
    public string? NombreDelRecordado { get; private set; }

    /// <summary>Pone el equipo recordado al arrancar, desde los ajustes (RF-E2.4).</summary>
    public void Recordar(string? serial, string? nombre)
    {
        lock (_cerrojo)
        {
            EquipoRecordado = serial;
            NombreDelRecordado = nombre;
        }
    }

    /// <summary>
    /// El usuario eligió un equipo en el menú (RF-E2.1): se recuerda y, si es otro, se corta la sesión actual (que
    /// libera el mouse como cualquier canal perdido, RF-E2.7) y se conecta el elegido sin esperar.
    /// </summary>
    public void CambiarEquipo(string serial)
    {
        ArgumentNullException.ThrowIfNull(serial);
        lock (_cerrojo)
        {
            EquipoRecordado = serial;
            NombreDelRecordado = _nombres.GetValueOrDefault(serial, NombreDelRecordado ?? serial);
            if (serial == _serialEnCurso)
            {
                return; // RF-E2.2
            }

            _cambioPedido = true;
            _intento?.Cancel();
            _pausa?.Cancel();
        }
    }

    /// <summary>Corre hasta que se cancela.</summary>
    public async Task EjecutarAsync(CancellationToken cancellationToken)
    {
        var vigilancia = Task.Run(() => VigilarEquiposAsync(cancellationToken), CancellationToken.None);
        try
        {
            await ConectarSiempreAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            await vigilancia.ConfigureAwait(false);
        }
    }

    private static bool MismaLista(IReadOnlyList<DeviceInfo> a, IReadOnlyList<DeviceInfo> b) => a.SequenceEqual(b);

    private static EstadoDeConexion SinElegido(IReadOnlyList<DeviceInfo> lista)
    {
        if (lista.FirstOrDefault(d => d.State == DeviceState.Unauthorized) is { } noAutorizado)
        {
            return new(EstadoConexion.NoAutorizado, "Acepta el aviso de depuración USB en el celular.", noAutorizado);
        }

        if (lista.FirstOrDefault(d => d.State == DeviceState.Ready) is { } antiguo)
        {
            return new(EstadoConexion.AndroidAntiguo, $"{antiguo.Nombre} tiene Android {antiguo.AndroidVersion}; Brinquito necesita Android {Requisitos.AndroidMinimo} o superior.", antiguo);
        }

        return new(EstadoConexion.SinDispositivo, "Conecta el celular por USB con la depuración USB activada.");
    }

    private async Task ConectarSiempreAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await IntentarAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }
#pragma warning disable CA1031 // Ningún error de ADB o del agente puede tumbar la app: se muestra y se reintenta.
            catch (Exception e)
#pragma warning restore CA1031
            {
                Avisar(new EstadoDeConexion(EstadoConexion.Error, e.Message, Estado.Dispositivo));
            }

            if (!await PausarAsync(cancellationToken).ConfigureAwait(false))
            {
                return;
            }
        }
    }

    /// <summary>Espera <see cref="Espera"/>, o nada si el usuario pidió cambiar de equipo. Falso si se canceló todo.</summary>
    private async Task<bool> PausarAsync(CancellationToken ct)
    {
        using var pausa = CancellationTokenSource.CreateLinkedTokenSource(ct);
        lock (_cerrojo)
        {
            if (_cambioPedido)
            {
                _cambioPedido = false;
                return true;
            }

            _pausa = pausa;
        }

        try
        {
            await Task.Delay(Espera, _tiempo, pausa.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // se canceló todo, o se pidió un cambio de equipo
        }
        finally
        {
            lock (_cerrojo)
            {
                _pausa = null;
                _cambioPedido = false;
            }
        }

        return !ct.IsCancellationRequested;
    }

    private async Task VigilarEquiposAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(Espera, _tiempo, ct).ConfigureAwait(false);
                Publicar(await _dispositivos.ListDevicesAsync(ct).ConfigureAwait(false));
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                return;
            }
#pragma warning disable CA1031 // Un fallo al listar lo muestra el ciclo de conexión; aquí solo se vuelve a intentar.
            catch (Exception)
#pragma warning restore CA1031
            {
            }
        }
    }

    private void Publicar(IReadOnlyList<DeviceInfo> lista)
    {
        var visibles = EquipoElegido.Visibles(lista);
        lock (_cerrojo)
        {
            foreach (var d in visibles.Where(d => d.Name is not null))
            {
                _nombres[d.Serial] = d.Nombre;
            }

            if (MismaLista(visibles, _equipos))
            {
                return;
            }

            _equipos = visibles;
        }

        EquiposCambiados?.Invoke(visibles);
    }

    private async Task IntentarAsync(CancellationToken ct)
    {
        var lista = await _dispositivos.ListDevicesAsync(ct).ConfigureAwait(false);
        Publicar(lista);
        string? recordado;
        string? nombreRecordado;
        lock (_cerrojo)
        {
            recordado = EquipoRecordado;
            nombreRecordado = NombreDelRecordado;
        }

        var eleccion = EquipoElegido.Elegir(lista, recordado);
        if (eleccion is null)
        {
            Avisar(SinElegido(lista));
            return;
        }

        var elegido = eleccion.Equipo;
        using var intento = CancellationTokenSource.CreateLinkedTokenSource(ct);
        lock (_cerrojo)
        {
            _intento = intento;
            _serialEnCurso = elegido.Serial;
        }

        try
        {
            await ConectarAsync(eleccion, nombreRecordado, recordado is null, intento.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (intento.IsCancellationRequested && !ct.IsCancellationRequested)
        {
            // El usuario eligió otro equipo (RF-E2.1): no es un error.
        }
        finally
        {
            lock (_cerrojo)
            {
                _intento = null;
                _serialEnCurso = null;
            }
        }
    }

    private async Task ConectarAsync(Eleccion eleccion, string? nombreRecordado, bool sinRecordado, CancellationToken ct)
    {
        var elegido = eleccion.Equipo;
        Avisar(new EstadoDeConexion(EstadoConexion.Conectando, $"Conectando con {elegido.Nombre}...", elegido));
        var canal = await _dispositivos.StartAgentAsync(elegido.Serial, ct).ConfigureAwait(false);
        await using (canal.ConfigureAwait(false))
        {
            var sesion = new AgentSession(canal, _tiempo);
            sesion.PortapapelesRecibido += _controlador.RecibirPortapapeles;
            await sesion.SaludarAsync(LimiteSaludo, ct).ConfigureAwait(false);
            if (_bordes is not null)
            {
                _controlador.Borde = _bordes.De(elegido.Serial); // RF-E3.2
            }

            SesionActual = sesion;
            SerialActivo = elegido.Serial;
            _controlador.ConectarAgente(sesion);
            var listo = $"Listo: empuja el mouse contra el borde para pasar a {elegido.Nombre}.";
            if (eleccion.Sustituto)
            {
                listo = $"{nombreRecordado ?? "El equipo que elegiste"} no está conectado; usando {elegido.Nombre}. " + listo;
            }
            else if (eleccion.HayOtros && sinRecordado)
            {
                listo += " Puedes cambiar de equipo en Equipos.";
            }

            Avisar(new EstadoDeConexion(EstadoConexion.Conectado, listo, elegido));
            string motivo;
            try
            {
                motivo = await sesion.EjecutarAsync(ct).ConfigureAwait(false);
            }
            finally
            {
                _controlador.DesconectarAgente();
                SesionActual = null;
                SerialActivo = null;
            }

            ct.ThrowIfCancellationRequested();
            Avisar(new EstadoDeConexion(EstadoConexion.Error, motivo + " Reintentando...", elegido));
        }
    }

    private void Avisar(EstadoDeConexion estado)
    {
        if (estado == Estado)
        {
            return;
        }

        Estado = estado;
        EstadoCambiado?.Invoke(estado);
    }
}
