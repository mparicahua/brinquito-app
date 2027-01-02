namespace Brinquito.Core.Archivos;

/// <summary>
/// Envuelve el archivo que se lee para copiarlo: entrega los bytes en bloques de como mucho
/// <see cref="Bloque"/>, espera lo que diga el <see cref="FrenoDeCopia"/> y avisa cuántos bytes salieron (para el
/// avance). Quien copia (ADB) no sabe nada del freno.
/// </summary>
public sealed class FlujoConFreno : Stream
{
    /// <summary>Tamaño máximo de cada lectura.</summary>
    public const int Bloque = 64 * 1024;

    private readonly Stream _interno;
    private readonly FrenoDeCopia _freno;
    private readonly TimeProvider _tiempo;
    private readonly Action<long> _leidos;
    private long _posicion;

    /// <param name="interno">El archivo abierto. Se cierra con este flujo.</param>
    /// <param name="freno">Cuánto esperar entre bloques.</param>
    /// <param name="tiempo">Reloj para las esperas.</param>
    /// <param name="leidos">Se llama con los bytes de cada bloque entregado.</param>
    public FlujoConFreno(Stream interno, FrenoDeCopia freno, TimeProvider tiempo, Action<long> leidos)
    {
        ArgumentNullException.ThrowIfNull(interno);
        ArgumentNullException.ThrowIfNull(freno);
        ArgumentNullException.ThrowIfNull(tiempo);
        ArgumentNullException.ThrowIfNull(leidos);
        _interno = interno;
        _freno = freno;
        _tiempo = tiempo;
        _leidos = leidos;
    }

    public override bool CanRead => true;

    public override bool CanSeek => false;

    public override bool CanWrite => false;

    /// <summary>El tamaño del archivo (hay quien lo pide para su propio avance).</summary>
    public override long Length => _interno.Length;

    public override long Position
    {
        get => _posicion;
        set => throw new NotSupportedException();
    }

    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        var leidos = await _interno.ReadAsync(buffer[..Math.Min(buffer.Length, Bloque)], cancellationToken).ConfigureAwait(false);
        if (leidos > 0)
        {
            var espera = _freno.Reservar(leidos);
            if (espera > TimeSpan.Zero)
            {
                await Task.Delay(espera, _tiempo, cancellationToken).ConfigureAwait(false);
            }

            Entregados(leidos);
        }

        return leidos;
    }

    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
        ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

    public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

    public override int Read(Span<byte> buffer)
    {
        var leidos = _interno.Read(buffer[..Math.Min(buffer.Length, Bloque)]);
        if (leidos > 0)
        {
            var espera = _freno.Reservar(leidos);
            if (espera > TimeSpan.Zero)
            {
                Thread.Sleep(espera);
            }

            Entregados(leidos);
        }

        return leidos;
    }

    public override void Flush()
    {
    }

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _interno.Dispose();
        }

        base.Dispose(disposing);
    }

    private void Entregados(int bytes)
    {
        _posicion += bytes;
        _leidos(bytes);
    }
}
