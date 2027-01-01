using Brinquito.Core.Modelo;
using Brinquito.Core.Protocolo;

namespace Brinquito.Core.Logica;

/// <summary>
/// Estados de design.md §4.2: <see cref="DeviceMode.NoDevice"/>, <see cref="DeviceMode.Ready"/>,
/// <see cref="DeviceMode.OnDevice"/> y <see cref="DeviceMode.Paused"/>. Cada evento devuelve las órdenes que hay
/// que ejecutar, en orden. Al salir del Modo dispositivo la primera orden es siempre <see cref="LiberarMouse"/> y la
/// segunda <see cref="LiberarTeclado"/>.
/// </summary>
public sealed class ModeStateMachine
{
    private (int X, int Y) _salida;

    public DeviceMode Modo { get; private set; } = DeviceMode.NoDevice;

    /// <summary>El agente respondió <c>LISTO</c>.</summary>
    public IReadOnlyList<Orden> AgenteConectado()
    {
        if (Modo == DeviceMode.NoDevice)
        {
            Modo = DeviceMode.Ready;
        }

        return [];
    }

    /// <summary>Se cortó el canal o el agente dejó de responder (RF-7.1, RF-7.2).</summary>
    public IReadOnlyList<Orden> CanalPerdido()
    {
        var eraDispositivo = Modo == DeviceMode.OnDevice;
        Modo = DeviceMode.NoDevice;
        return eraDispositivo ? [new LiberarMouse(), new LiberarTeclado(), new MoverPuntero(_salida.X, _salida.Y)] : [];
    }

    /// <summary>El empuje en el borde llegó al mínimo (RF-3.1). <paramref name="x"/> e <paramref name="y"/> son el punto de salida.</summary>
    public IReadOnlyList<Orden> Saltar(int x, int y)
    {
        if (Modo != DeviceMode.Ready)
        {
            return [];
        }

        Modo = DeviceMode.OnDevice;
        _salida = (x, y);

        // Android esconde el puntero de un mouse quieto; un ida y vuelta de 1 lo hace aparecer (design.md §5.3).
        // El teclado existe solo en Modo dispositivo (RF-13, ADR 0012). El portapapeles va antes que el teclado, así
        // el texto ya está puesto cuando llega la primera tecla (RF-14.1).
        return
        [
            new CapturarMouse(),
            new CapturarTeclado(),
            new EnviarMensaje(new Mover(1, 0)),
            new EnviarMensaje(new Mover(-1, 0)),
            new MandarPortapapelesAlCelular(),
            new EnviarMensaje(new Teclado(true)),
        ];
    }

    /// <summary>
    /// Se presionó la tecla de regreso (RF-6.1). Es la única vuelta que trae el portapapeles del celular: al volver
    /// por un fallo no se espera nada del celular (RF-14.2, RF-14.4).
    /// </summary>
    public IReadOnlyList<Orden> TeclaDeRegreso()
    {
        var ordenes = Volver(DeviceMode.Ready);
        return ordenes.Count == 0 ? ordenes : [.. ordenes, new TraerPortapapelesDelCelular()];
    }

    /// <summary>Se bloqueó la sesión o se abrió <c>Ctrl+Alt+Supr</c> (RF-7.4).</summary>
    public IReadOnlyList<Orden> SesionBloqueada() => Volver(DeviceMode.Ready);

    /// <summary>El usuario pausó el salto (RF-8.2).</summary>
    public IReadOnlyList<Orden> Pausar() => Modo == DeviceMode.NoDevice ? [] : Volver(DeviceMode.Paused, forzar: true);

    /// <summary>El usuario reanudó el salto.</summary>
    public IReadOnlyList<Orden> Reanudar()
    {
        if (Modo == DeviceMode.Paused)
        {
            Modo = DeviceMode.Ready;
        }

        return [];
    }

    /// <summary>La app se cierra: si el mouse está en el dispositivo, vuelve a la PC (RF-7.3).</summary>
    public IReadOnlyList<Orden> Detener() => Volver(Modo == DeviceMode.OnDevice ? DeviceMode.Ready : Modo);

    private IReadOnlyList<Orden> Volver(DeviceMode destino, bool forzar = false)
    {
        if (Modo != DeviceMode.OnDevice)
        {
            if (forzar)
            {
                Modo = destino;
            }

            return [];
        }

        Modo = destino;
        // Primero se devuelven el mouse y el teclado; después se sueltan botones y teclas en el dispositivo y se
        // quita el teclado (RF-12.2, RF-13).
        return
        [
            new LiberarMouse(),
            new LiberarTeclado(),
            new MoverPuntero(_salida.X, _salida.Y),
            new EnviarMensaje(new Botones(MouseButtons.None)),
            new EnviarMensaje(Teclas.Vacio),
            new EnviarMensaje(new Teclado(false)),
        ];
    }
}
