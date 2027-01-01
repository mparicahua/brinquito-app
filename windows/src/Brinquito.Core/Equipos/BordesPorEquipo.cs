using Brinquito.Core.Modelo;

namespace Brinquito.Core.Equipos;

/// <summary>
/// El borde de salto de cada equipo (RF-E3, RF-2.3). Un equipo que todavía no tiene uno usa el de
/// <see cref="PorDefecto"/>. Se puede usar desde varios hilos.
/// </summary>
public sealed class BordesPorEquipo(JumpEdge porDefecto, IReadOnlyDictionary<string, JumpEdge>? guardados = null)
{
    private readonly Lock _cerrojo = new();
    private readonly Dictionary<string, JumpEdge> _bordes = guardados is null ? [] : new(guardados);

    private JumpEdge _porDefecto = porDefecto;

    /// <summary>El borde de un equipo nuevo: el que esté puesto cuando no hay equipo conectado (RF-E3.2).</summary>
    public JumpEdge PorDefecto
    {
        get
        {
            lock (_cerrojo)
            {
                return _porDefecto;
            }
        }

        set
        {
            lock (_cerrojo)
            {
                _porDefecto = value;
            }
        }
    }

    /// <summary>Copia de todos los bordes guardados, para escribirlos en los ajustes.</summary>
    public IReadOnlyDictionary<string, JumpEdge> Todos
    {
        get
        {
            lock (_cerrojo)
            {
                return new Dictionary<string, JumpEdge>(_bordes);
            }
        }
    }

    public JumpEdge De(string serial)
    {
        lock (_cerrojo)
        {
            return _bordes.TryGetValue(serial, out var borde) ? borde : _porDefecto;
        }
    }

    public void Poner(string serial, JumpEdge borde)
    {
        lock (_cerrojo)
        {
            _bordes[serial] = borde;
        }
    }
}
