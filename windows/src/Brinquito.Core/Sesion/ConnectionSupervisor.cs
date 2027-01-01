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
/// empezar solo (RF-1, RF-7.5). En el hito 1 usa el primer dispositivo compatible (RF-1.6).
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

    public ConnectionSupervisor(IDeviceManager dispositivos, BrinquitoController controlador, TimeProvider tiempo)
    {
        ArgumentNullException.ThrowIfNull(dispositivos);
        ArgumentNullException.ThrowIfNull(controlador);
        ArgumentNullException.ThrowIfNull(tiempo);
        _dispositivos = dispositivos;
        _controlador = controlador;
        _tiempo = tiempo;
    }

    /// <summary>Cambió el estado. Puede avisarse desde cualquier hilo.</summary>
    public event Action<EstadoDeConexion>? EstadoCambiado;

    public EstadoDeConexion Estado { get; private set; } =
        new(EstadoConexion.SinDispositivo, "Buscando el celular...");

    /// <summary>La sesión activa, para mostrar la latencia (T5.3).</summary>
    public AgentSession? SesionActual { get; private set; }

    /// <summary>Corre hasta que se cancela.</summary>
    public async Task EjecutarAsync(CancellationToken cancellationToken)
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

            try
            {
                await Task.Delay(Espera, _tiempo, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    private async Task IntentarAsync(CancellationToken ct)
    {
        var lista = await _dispositivos.ListDevicesAsync(ct).ConfigureAwait(false);
        var elegido = lista.FirstOrDefault(Compatible);
        if (elegido is null)
        {
            Avisar(SinElegido(lista));
            return;
        }

        Avisar(new EstadoDeConexion(EstadoConexion.Conectando, $"Conectando con {elegido.Model}...", elegido));
        var canal = await _dispositivos.StartAgentAsync(elegido.Serial, ct).ConfigureAwait(false);
        await using (canal.ConfigureAwait(false))
        {
            var sesion = new AgentSession(canal, _tiempo);
            sesion.PortapapelesRecibido += _controlador.RecibirPortapapeles;
            await sesion.SaludarAsync(LimiteSaludo, ct).ConfigureAwait(false);
            SesionActual = sesion;
            _controlador.ConectarAgente(sesion);
            Avisar(new EstadoDeConexion(EstadoConexion.Conectado, $"Listo: empuja el mouse contra el borde para pasar a {elegido.Model}.", elegido));
            string motivo;
            try
            {
                motivo = await sesion.EjecutarAsync(ct).ConfigureAwait(false);
            }
            finally
            {
                _controlador.DesconectarAgente();
                SesionActual = null;
            }

            if (!ct.IsCancellationRequested)
            {
                Avisar(new EstadoDeConexion(EstadoConexion.Error, motivo + " Reintentando...", elegido));
            }
        }
    }

    private static bool Compatible(DeviceInfo d) =>
        d.State == DeviceState.Ready && d.AndroidVersion is null or >= Requisitos.AndroidMinimo;

    private static EstadoDeConexion SinElegido(IReadOnlyList<DeviceInfo> lista)
    {
        if (lista.FirstOrDefault(d => d.State == DeviceState.Unauthorized) is { } noAutorizado)
        {
            return new(EstadoConexion.NoAutorizado, "Acepta el aviso de depuración USB en el celular.", noAutorizado);
        }

        if (lista.FirstOrDefault(d => d.State == DeviceState.Ready) is { } antiguo)
        {
            return new(EstadoConexion.AndroidAntiguo, $"{antiguo.Model} tiene Android {antiguo.AndroidVersion}; Brinquito necesita Android {Requisitos.AndroidMinimo} o superior.", antiguo);
        }

        return new(EstadoConexion.SinDispositivo, "Conecta el celular por USB con la depuración USB activada.");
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
