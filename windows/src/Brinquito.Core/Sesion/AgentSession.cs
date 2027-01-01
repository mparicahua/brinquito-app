using System.Threading.Channels;
using Brinquito.Core.Logica;
using Brinquito.Core.Protocolo;
using Brinquito.Core.Puertos;

namespace Brinquito.Core.Sesion;

/// <summary>
/// Una conexión viva con el agente sobre un <see cref="IDeviceChannel"/>: saludo (<c>HOLA</c>/<c>LISTO</c>),
/// cola de envío, lectura de respuestas y latido (design.md §5.3 y §6, arquitectura.md §5).
/// </summary>
/// <remarks>
/// <see cref="Enviar"/> nunca bloquea: pone el mensaje en una cola que vacía <see cref="EjecutarAsync"/>, así un
/// envío lento no frena el mouse. <see cref="EjecutarAsync"/> termina en cuanto se corta el canal o el agente
/// deja de responder (RF-7.1, RF-7.2).
/// </remarks>
public sealed class AgentSession : IAgentLink
{
    /// <summary>Intervalos más largos que esto entre dos <c>MOVER</c> se toman como una pausa del usuario.</summary>
    public static readonly TimeSpan PausaEntreMovimientos = TimeSpan.FromMilliseconds(100);

    private readonly IDeviceChannel _canal;
    private readonly TimeProvider _tiempo;
    private readonly ProtocolReader _lector = new();
    private readonly Channel<Mensaje> _cola = Channel.CreateUnbounded<Mensaje>(new UnboundedChannelOptions { SingleReader = true });
    private readonly byte[] _buffer = new byte[4096];
    private long? _ultimoMover;

    public AgentSession(IDeviceChannel canal, TimeProvider tiempo)
    {
        ArgumentNullException.ThrowIfNull(canal);
        ArgumentNullException.ThrowIfNull(tiempo);
        _canal = canal;
        _tiempo = tiempo;
        Latido = new Heartbeat(tiempo);
    }

    /// <summary>El agente mandó su portapapeles (hito 3). Se avisa en el hilo de lectura; no debe bloquear.</summary>
    public event Action<Portapapeles>? PortapapelesRecibido;

    /// <summary>Lo que contestó el agente al saludo.</summary>
    public Listo? Listo { get; private set; }

    /// <summary>Latido y latencia de ida y vuelta (T5.3).</summary>
    public Heartbeat Latido { get; private set; }

    /// <summary>Tiempo entre envíos de <c>MOVER</c> seguidos, sin contar pausas (RNF-2, T5.3).</summary>
    public LatencyStats IntervalosDeMovimiento { get; } = new();

    /// <summary>Manda <c>HOLA</c> y espera <c>LISTO</c> (RF-1.4).</summary>
    /// <exception cref="AgentException">El agente contestó con un error, cerró o no respondió a tiempo.</exception>
    public async Task<Listo> SaludarAsync(TimeSpan limite, CancellationToken cancellationToken)
    {
        using var plazo = new CancellationTokenSource(limite, _tiempo);
        using var enlazado = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, plazo.Token);
        try
        {
            await _canal.SendAsync(ProtocolWriter.Escribir(new Hola(ProtocolVersion.Actual)), enlazado.Token).ConfigureAwait(false);
            while (true)
            {
                var leidos = await _canal.ReceiveAsync(_buffer, enlazado.Token).ConfigureAwait(false);
                if (leidos == 0)
                {
                    throw new AgentException("El agente cerró la conexión antes de saludar.");
                }

                _lector.Agregar(_buffer.AsSpan(0, leidos));
                while (_lector.TryLeer(out var mensaje))
                {
                    switch (mensaje)
                    {
                        case Listo listo:
                            Listo = listo;
                            Latido = new Heartbeat(_tiempo);
                            return listo;
                        case ErrorAgente error:
                            throw new AgentException(error.Codigo);
                    }
                }
            }
        }
        catch (OperationCanceledException) when (plazo.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            throw new AgentException($"El agente no respondió en {limite.TotalSeconds:0.#} s.");
        }
        catch (ProtocolException e)
        {
            throw new AgentException("El agente respondió algo que no es del protocolo.", e);
        }
    }

    /// <inheritdoc/>
    public void Enviar(Mensaje mensaje) => _cola.Writer.TryWrite(mensaje);

    /// <summary>
    /// Mantiene la conexión hasta que se corta, el agente deja de responder o se cancela. Devuelve el motivo en una
    /// frase. Al cancelar, intenta mandar <c>CHAU</c> para que el agente quite el mouse en el acto.
    /// </summary>
    public async Task<string> EjecutarAsync(CancellationToken cancellationToken)
    {
        using var fin = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var tareas = new[]
        {
            EscribirAsync(fin.Token),
            LeerAsync(fin.Token),
            LatirAsync(fin.Token),
        };
        var primera = await Task.WhenAny(tareas).ConfigureAwait(false);
        await fin.CancelAsync().ConfigureAwait(false);
        _cola.Writer.TryComplete();
        await Task.WhenAll(tareas.Select(t => t.ContinueWith(_ => { }, TaskScheduler.Default))).ConfigureAwait(false);

        if (cancellationToken.IsCancellationRequested)
        {
            await DespedirseAsync().ConfigureAwait(false);
            return "Brinquito se detuvo.";
        }

        return primera.IsCompletedSuccessfully ? primera.Result : "Se perdió la conexión con el celular.";
    }

    private async Task<string> EscribirAsync(CancellationToken ct)
    {
        try
        {
            await foreach (var mensaje in _cola.Reader.ReadAllAsync(ct).ConfigureAwait(false))
            {
                if (mensaje is Mover)
                {
                    var ahora = _tiempo.GetTimestamp();
                    if (_ultimoMover is { } antes && _tiempo.GetElapsedTime(antes, ahora) is var intervalo && intervalo <= PausaEntreMovimientos)
                    {
                        IntervalosDeMovimiento.Agregar(intervalo);
                    }

                    _ultimoMover = ahora;
                }

                await _canal.SendAsync(ProtocolWriter.Escribir(mensaje), ct).ConfigureAwait(false);
            }

            return "Brinquito se detuvo.";
        }
        catch (OperationCanceledException)
        {
            return "Brinquito se detuvo.";
        }
#pragma warning disable CA1031 // Cualquier error del canal (cable, socket) es "se perdió la conexión", no un cierre de la app.
        catch (Exception e)
#pragma warning restore CA1031
        {
            return "No se pudo mandar al celular: " + e.Message;
        }
    }

    private async Task<string> LeerAsync(CancellationToken ct)
    {
        try
        {
            while (true)
            {
                var leidos = await _canal.ReceiveAsync(_buffer, ct).ConfigureAwait(false);
                if (leidos == 0)
                {
                    return "El celular cerró la conexión (¿se desconectó el cable?).";
                }

                _lector.Agregar(_buffer.AsSpan(0, leidos));
                while (_lector.TryLeer(out var mensaje))
                {
                    switch (mensaje)
                    {
                        case Eco eco:
                            Latido.RecibirEco(eco);
                            break;
                        case Portapapeles portapapeles:
                            PortapapelesRecibido?.Invoke(portapapeles);
                            break;
                        case ErrorAgente error:
                            return AgentException.Describir(error.Codigo);
                    }
                }
            }
        }
        catch (OperationCanceledException)
        {
            return "Brinquito se detuvo.";
        }
        catch (ProtocolException e)
        {
            return "El agente mandó algo que no es del protocolo: " + e.Message;
        }
#pragma warning disable CA1031 // Ver EscribirAsync.
        catch (Exception e)
#pragma warning restore CA1031
        {
            return "Se cortó la conexión con el celular: " + e.Message;
        }
    }

    private async Task<string> LatirAsync(CancellationToken ct)
    {
        try
        {
            while (true)
            {
                Enviar(Latido.CrearLatido());
                await Task.Delay(Heartbeat.Intervalo, _tiempo, ct).ConfigureAwait(false);
                if (Latido.Perdido)
                {
                    return "El celular dejó de responder.";
                }
            }
        }
        catch (OperationCanceledException)
        {
            return "Brinquito se detuvo.";
        }
    }

    private async Task DespedirseAsync()
    {
        try
        {
            using var plazo = new CancellationTokenSource(TimeSpan.FromMilliseconds(300), _tiempo);
            await _canal.SendAsync(ProtocolWriter.Escribir(Chau.Instancia), plazo.Token).ConfigureAwait(false);
        }
#pragma warning disable CA1031 // Despedirse es un favor: si el canal ya no está, el agente se cierra solo.
        catch (Exception)
#pragma warning restore CA1031
        {
        }
    }
}
