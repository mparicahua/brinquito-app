using System.Globalization;

namespace Brinquito.Core.Archivos;

/// <summary>Cómo va un envío, para la ventana de avance (RF-A4.1).</summary>
/// <param name="Archivo">Nombre del archivo que se está copiando.</param>
/// <param name="Numero">Cuál es, contando desde 1.</param>
/// <param name="Archivos">Cuántos archivos tiene el envío.</param>
/// <param name="Copiados">Bytes copiados del envío entero.</param>
/// <param name="Total">Bytes del envío entero.</param>
/// <param name="BytesPorSegundo">Velocidad de los últimos segundos, o <c>null</c> si aún no se sabe.</param>
/// <param name="Falta">Tiempo que falta a esa velocidad, o <c>null</c>.</param>
public sealed record Avance(string Archivo, int Numero, int Archivos, long Copiados, long Total, double? BytesPorSegundo, TimeSpan? Falta)
{
    /// <summary>Fracción de 0 a 1.</summary>
    public double Fraccion => Total <= 0 ? 1 : Math.Clamp((double)Copiados / Total, 0, 1);

    /// <summary>"2 de 5 · 340 MB de 820 MB · 28 MB/s · faltan 17 s".</summary>
    public string Detalle()
    {
        var texto = $"{Numero} de {Archivos} · {Bytes.Texto(Copiados)} de {Bytes.Texto(Total)}";
        if (BytesPorSegundo is { } velocidad)
        {
            texto += $" · {Bytes.Texto((long)velocidad)}/s";
        }

        if (Falta is { } falta)
        {
            texto += " · faltan " + Duracion(falta);
        }

        return texto;
    }

    private static string Duracion(TimeSpan t) =>
        t.TotalSeconds < 60
            ? Math.Max(1, (int)Math.Ceiling(t.TotalSeconds)).ToString(CultureInfo.InvariantCulture) + " s"
            : ((int)t.TotalMinutes).ToString(CultureInfo.InvariantCulture) + " min " + t.Seconds.ToString(CultureInfo.InvariantCulture) + " s";
}

/// <summary>
/// Junta lo copiado de cada archivo en un avance total, con la velocidad de los últimos 3 s y el tiempo que falta
/// (RF-A4.1). Se puede consultar desde otro hilo.
/// </summary>
public sealed class AvanceDeCopia
{
    /// <summary>La velocidad se calcula con lo copiado en esta ventana.</summary>
    public static readonly TimeSpan Ventana = TimeSpan.FromSeconds(3);

    private readonly TimeProvider _tiempo;
    private readonly int _archivos;
    private readonly long _total;
    private readonly Queue<(long Marca, long Copiados)> _muestras = new();
    private readonly Lock _cerrojo = new();
    private string _archivo = string.Empty;
    private int _numero;
    private long _copiados;

    public AvanceDeCopia(TimeProvider tiempo, int archivos, long total)
    {
        ArgumentNullException.ThrowIfNull(tiempo);
        _tiempo = tiempo;
        _archivos = archivos;
        _total = total;
    }

    /// <summary>Empieza el siguiente archivo.</summary>
    public void EmpezarArchivo(string nombre)
    {
        lock (_cerrojo)
        {
            _archivo = nombre;
            _numero++;
        }
    }

    /// <summary>Suma bytes copiados.</summary>
    public void Sumar(long bytes)
    {
        lock (_cerrojo)
        {
            _copiados += bytes;
            var ahora = _tiempo.GetTimestamp();
            _muestras.Enqueue((ahora, _copiados));
            while (_muestras.Count > 2 && _tiempo.GetElapsedTime(_muestras.Peek().Marca, ahora) > Ventana)
            {
                _muestras.Dequeue();
            }
        }
    }

    /// <summary>Cómo va ahora.</summary>
    public Avance Actual()
    {
        lock (_cerrojo)
        {
            double? velocidad = null;
            TimeSpan? falta = null;
            if (_muestras.Count >= 2)
            {
                var (marcaInicial, copiadosIniciales) = _muestras.Peek();
                var lapso = _tiempo.GetElapsedTime(marcaInicial, _muestras.Last().Marca);
                if (lapso >= TimeSpan.FromMilliseconds(500))
                {
                    velocidad = (_copiados - copiadosIniciales) / lapso.TotalSeconds;
                    if (velocidad > 0)
                    {
                        falta = TimeSpan.FromSeconds(Math.Max(0, _total - _copiados) / velocidad.Value);
                    }
                }
            }

            return new Avance(_archivo, _numero, _archivos, _copiados, _total, velocidad, falta);
        }
    }
}

/// <summary>Tamaños para el usuario: "820 MB", "1,2 GB", "369 KB".</summary>
public static class Bytes
{
    public static string Texto(long bytes)
    {
        string[] unidades = ["B", "KB", "MB", "GB", "TB"];
        double valor = Math.Max(0, bytes);
        var i = 0;
        while (valor >= 1024 && i < unidades.Length - 1)
        {
            valor /= 1024;
            i++;
        }

        var formato = valor >= 10 || i == 0 ? "0" : "0.#";
        return valor.ToString(formato, CultureInfo.InvariantCulture).Replace('.', ',') + " " + unidades[i];
    }
}
