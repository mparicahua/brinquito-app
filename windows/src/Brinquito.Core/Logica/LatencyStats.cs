namespace Brinquito.Core.Logica;

/// <summary>Últimas muestras de un tiempo (latencia o intervalo) con mediana, percentil 95 y máximo (T5.3).</summary>
public sealed class LatencyStats
{
    private readonly TimeSpan[] _muestras;
    private readonly Lock _candado = new();
    private int _siguiente;

    public LatencyStats(int capacidad = 2000)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(capacidad, 1);
        _muestras = new TimeSpan[capacidad];
    }

    /// <summary>Cuántas muestras hay (hasta la capacidad).</summary>
    public int Cantidad { get; private set; }

    public void Agregar(TimeSpan muestra)
    {
        lock (_candado)
        {
            _muestras[_siguiente] = muestra;
            _siguiente = (_siguiente + 1) % _muestras.Length;
            Cantidad = Math.Min(Cantidad + 1, _muestras.Length);
        }
    }

    /// <summary>Mediana, percentil 95 y máximo, o <c>null</c> sin muestras.</summary>
    public (TimeSpan Mediana, TimeSpan P95, TimeSpan Maximo)? Resumen()
    {
        TimeSpan[] copia;
        lock (_candado)
        {
            if (Cantidad == 0)
            {
                return null;
            }

            copia = _muestras[..Cantidad];
        }

        Array.Sort(copia);
        return (copia[copia.Length / 2], copia[Math.Min(copia.Length - 1, copia.Length * 95 / 100)], copia[^1]);
    }
}
