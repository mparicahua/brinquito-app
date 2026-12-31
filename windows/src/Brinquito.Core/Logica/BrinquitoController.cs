using Brinquito.Core.Modelo;
using Brinquito.Core.Protocolo;
using Brinquito.Core.Puertos;

namespace Brinquito.Core.Logica;

/// <summary>
/// Une las piezas del núcleo (design.md §4): escucha la entrada de la PC, decide con <see cref="EdgeDetector"/>
/// y <see cref="ModeStateMachine"/> y, en Modo dispositivo, manda el movimiento agrupado con
/// <see cref="MotionCoalescer"/>, los botones y la rueda.
/// </summary>
/// <remarks>
/// Los eventos pueden llegar desde varios hilos (el de Windows y el de la conexión): todo pasa por un candado y
/// nada aquí espera E/S. Al salir del Modo dispositivo, lo primero es liberar el mouse.
/// </remarks>
public sealed class BrinquitoController : IDisposable
{
    private readonly Lock _candado = new();
    private readonly IInputEvents _entrada;
    private readonly ILocalMouse _mouse;
    private readonly ModeStateMachine _estados = new();
    private readonly EdgeDetector _borde;
    private readonly MotionCoalescer _movimiento;
    private readonly ITimer _envioPendiente;
    private IAgentLink? _agente;
    private int _ruedaPendiente;
    private bool _cerrado;

    public BrinquitoController(IInputEvents entrada, ILocalMouse mouse, IDesktopLayout escritorio, TimeProvider tiempo)
    {
        ArgumentNullException.ThrowIfNull(entrada);
        ArgumentNullException.ThrowIfNull(mouse);
        ArgumentNullException.ThrowIfNull(tiempo);
        _entrada = entrada;
        _mouse = mouse;
        _borde = new EdgeDetector(escritorio, JumpEdge.Right, tiempo);
        _movimiento = new MotionCoalescer(tiempo);
        _envioPendiente = tiempo.CreateTimer(_ => EnviarPendiente(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);

        _entrada.MouseMoved += AlMover;
        _entrada.ButtonsChanged += AlCambiarBotones;
        _entrada.WheelTurned += AlGirarRueda;
        _entrada.ReturnKeyPressed += AlPresionarRegreso;
        _entrada.SessionLocked += AlBloquearSesion;
    }

    /// <summary>Cambió el modo. Se avisa fuera del candado.</summary>
    public event Action<DeviceMode>? ModoCambiado;

    public DeviceMode Modo
    {
        get
        {
            lock (_candado)
            {
                return _estados.Modo;
            }
        }
    }

    /// <summary>Borde de salto (RF-2.1).</summary>
    public JumpEdge Borde
    {
        get
        {
            lock (_candado)
            {
                return _borde.Borde;
            }
        }

        set
        {
            lock (_candado)
            {
                _borde.Borde = value;
            }
        }
    }

    /// <summary>Multiplicador de velocidad en el dispositivo (RF-4.3).</summary>
    public double Velocidad
    {
        get
        {
            lock (_candado)
            {
                return _movimiento.Velocidad;
            }
        }

        set
        {
            lock (_candado)
            {
                _movimiento.Velocidad = value;
            }
        }
    }

    /// <summary>El agente está listo: desde ahora se puede saltar.</summary>
    public void ConectarAgente(IAgentLink agente)
    {
        ArgumentNullException.ThrowIfNull(agente);
        Aplicar(() =>
        {
            _agente = agente;
            return _estados.AgenteConectado();
        });
    }

    /// <summary>Se perdió el agente: si el mouse estaba en el dispositivo, vuelve a la PC (RF-7.1).</summary>
    public void DesconectarAgente() => Aplicar(() =>
    {
        _agente = null;
        return _estados.CanalPerdido();
    });

    /// <summary>Desactiva el salto (RF-8.2).</summary>
    public void Pausar() => Aplicar(_estados.Pausar);

    /// <summary>Vuelve a activar el salto.</summary>
    public void Reanudar() => Aplicar(_estados.Reanudar);

    /// <summary>Deja de escuchar la entrada y devuelve el mouse a la PC (RF-7.3).</summary>
    public void Dispose()
    {
        _entrada.MouseMoved -= AlMover;
        _entrada.ButtonsChanged -= AlCambiarBotones;
        _entrada.WheelTurned -= AlGirarRueda;
        _entrada.ReturnKeyPressed -= AlPresionarRegreso;
        _entrada.SessionLocked -= AlBloquearSesion;
        Aplicar(_estados.Detener);
        lock (_candado)
        {
            _cerrado = true;
        }

        _envioPendiente.Dispose();
    }

    private void AlMover(MouseMove movimiento) => Aplicar(() =>
    {
        switch (_estados.Modo)
        {
            case DeviceMode.Ready when _borde.Mover(movimiento):
                return _estados.Saltar(movimiento.CursorX, movimiento.CursorY);
            case DeviceMode.OnDevice:
                if (_movimiento.Agregar(movimiento.Dx, movimiento.Dy))
                {
                    EnviarMovimiento();
                }
                else if (_movimiento.HayPendiente)
                {
                    _envioPendiente.Change(MotionCoalescer.Ventana, Timeout.InfiniteTimeSpan);
                }

                break;
        }

        return [];
    });

    private void AlCambiarBotones(MouseButtons botones) => Aplicar(() =>
    {
        _borde.Botones = botones;
        if (_estados.Modo == DeviceMode.OnDevice)
        {
            EnviarMovimiento();
            _agente?.Enviar(new Botones(botones));
        }

        return [];
    });

    private void AlGirarRueda(int pasos) => Aplicar(() =>
    {
        if (_estados.Modo == DeviceMode.OnDevice)
        {
            EnviarMovimiento();
            _ruedaPendiente += pasos;
            while (_ruedaPendiente != 0)
            {
                var parte = (sbyte)Math.Clamp(_ruedaPendiente, sbyte.MinValue, sbyte.MaxValue);
                _agente?.Enviar(new Rueda(parte));
                _ruedaPendiente -= parte;
            }
        }

        return [];
    });

    private void AlPresionarRegreso() => Aplicar(_estados.TeclaDeRegreso);

    private void AlBloquearSesion() => Aplicar(_estados.SesionBloqueada);

    private void EnviarPendiente() => Aplicar(() =>
    {
        if (_estados.Modo == DeviceMode.OnDevice)
        {
            EnviarMovimiento();
        }

        return [];
    });

    /// <summary>Manda lo que haya pendiente de movimiento. Se llama con el candado tomado.</summary>
    private void EnviarMovimiento()
    {
        foreach (var mover in _movimiento.Tomar())
        {
            _agente?.Enviar(mover);
        }
    }

    private void Aplicar(Func<IReadOnlyList<Orden>> evento)
    {
        DeviceMode antes;
        DeviceMode despues;
        lock (_candado)
        {
            if (_cerrado)
            {
                return;
            }

            antes = _estados.Modo;
            var ordenes = evento();
            despues = _estados.Modo;
            if (antes != despues)
            {
                // Entrar o salir del dispositivo empieza de cero: sin movimiento, rueda ni empuje viejos.
                _movimiento.Reiniciar();
                _ruedaPendiente = 0;
                _borde.Reiniciar();
                _envioPendiente.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
            }

            foreach (var orden in ordenes)
            {
                Ejecutar(orden);
            }
        }

        if (antes != despues)
        {
            ModoCambiado?.Invoke(despues);
        }
    }

    private void Ejecutar(Orden orden)
    {
        switch (orden)
        {
            case LiberarMouse:
                try
                {
                    _mouse.Release();
                }
#pragma warning disable CA1031 // Liberar el mouse nunca puede tumbar el resto de las órdenes (RF-7).
                catch (Exception)
#pragma warning restore CA1031
                {
                    // El contrato de ILocalMouse dice que no lanza; si lo hace, seguimos.
                }

                break;
            case CapturarMouse:
                _mouse.Capture();
                break;
            case MoverPuntero p:
                _mouse.MoveCursorTo(p.X, p.Y);
                break;
            case EnviarMensaje e:
                _agente?.Enviar(e.Mensaje);
                break;
        }
    }
}
