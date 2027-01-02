using Brinquito.Core.Archivos;
using Microsoft.Extensions.Time.Testing;

namespace Brinquito.Core.Tests.Archivos;

/// <summary>TA1.2: arranque suave y menos ritmo con el mouse en el celular (R-A2, RNF-A2).</summary>
public class FrenoDeCopiaTests
{
    private const int Bloque = 64 * 1024;
    private readonly FakeTimeProvider _tiempo = new();
    private bool _mouseEnCelular;
    private TimeSpan? _latido;

    private FrenoDeCopia Crear()
    {
        var freno = new FrenoDeCopia(_tiempo, () => _mouseEnCelular, () => _latido);
        freno.Empezar();
        return freno;
    }

    [Fact]
    public void AlEmpezarVaDespacioYSubeHastaNoTenerLimite()
    {
        var freno = Crear();

        Assert.Equal(FrenoDeCopia.VelocidadInicial, freno.Limite());
        _tiempo.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal((FrenoDeCopia.VelocidadInicial + FrenoDeCopia.VelocidadPlena) / 2, freno.Limite()!.Value, (double)FrenoDeCopia.VelocidadPlena / 100);
        _tiempo.Advance(TimeSpan.FromSeconds(1));
        Assert.Null(freno.Limite());
    }

    [Fact]
    public void ReservarHaceEsperarLoJustoParaNoPasarDelLimite()
    {
        var freno = Crear();

        Assert.Equal(TimeSpan.Zero, freno.Reservar(Bloque)); // el primero sale ya
        var espera = freno.Reservar(Bloque); // el segundo espera lo que tarda el primero a 2 MB/s
        Assert.Equal((double)Bloque / FrenoDeCopia.VelocidadInicial, espera.TotalSeconds, 0.001);
    }

    [Fact]
    public void EnElArranqueNoPasaDeLoQueDebe()
    {
        var freno = Crear();
        var fin = _tiempo.GetUtcNow() + TimeSpan.FromSeconds(1);
        long mandados = 0;
        while (_tiempo.GetUtcNow() < fin)
        {
            _tiempo.Advance(freno.Reservar(Bloque));
            mandados += Bloque;
        }

        // En el primer segundo la velocidad va de 2 a 16 MB/s: en promedio, unos 9 MB.
        Assert.InRange(mandados, 8L * 1024 * 1024, 10L * 1024 * 1024);
    }

    [Fact]
    public void DespuesDelArranqueNoEspera()
    {
        var freno = Crear();
        _tiempo.Advance(FrenoDeCopia.Arranque);

        for (var i = 0; i < 100; i++)
        {
            Assert.Equal(TimeSpan.Zero, freno.Reservar(Bloque));
        }
    }

    [Fact]
    public void ConElMouseEnElCelularYElLatidoAltoBajaALaMitad()
    {
        var freno = Crear();
        _tiempo.Advance(FrenoDeCopia.Arranque);
        _mouseEnCelular = true;
        _latido = TimeSpan.FromMilliseconds(11);

        Assert.Equal(FrenoDeCopia.VelocidadReducida, freno.Limite());
        Assert.True(freno.Reducido);
    }

    [Fact]
    public void ConElMouseEnLaPcNoImportaElLatido()
    {
        var freno = Crear();
        _tiempo.Advance(FrenoDeCopia.Arranque);
        _latido = TimeSpan.FromMilliseconds(30);

        Assert.Null(freno.Limite());
        Assert.False(freno.Reducido);
    }

    [Fact]
    public void VuelveALaVelocidadPlenaCuandoElLatidoSeNormalizaNoAntes()
    {
        var freno = Crear();
        _tiempo.Advance(FrenoDeCopia.Arranque);
        _mouseEnCelular = true;
        _latido = TimeSpan.FromMilliseconds(10);
        Assert.NotNull(freno.Limite());

        _latido = TimeSpan.FromMilliseconds(6); // entre 5 y 8 ms: sigue reducido (no salta de un lado a otro)
        Assert.Equal(FrenoDeCopia.VelocidadReducida, freno.Limite());

        _latido = TimeSpan.FromMilliseconds(3);
        Assert.Null(freno.Limite());
    }

    [Fact]
    public void AlVolverElMouseALaPcDejaDeFrenar()
    {
        var freno = Crear();
        _tiempo.Advance(FrenoDeCopia.Arranque);
        _mouseEnCelular = true;
        _latido = TimeSpan.FromMilliseconds(20);
        Assert.True(freno.Limite() is not null);

        _mouseEnCelular = false;
        Assert.Null(freno.Limite());
    }

    [Fact]
    public void SinLatidoConocidoNoFrena()
    {
        var freno = Crear();
        _tiempo.Advance(FrenoDeCopia.Arranque);
        _mouseEnCelular = true;

        Assert.Null(freno.Limite());
    }

    [Fact]
    public void CadaEnvioVuelveAHacerElArranqueSuave()
    {
        var freno = Crear();
        _tiempo.Advance(TimeSpan.FromSeconds(10));
        Assert.Null(freno.Limite());

        freno.Empezar();
        Assert.Equal(FrenoDeCopia.VelocidadInicial, freno.Limite());
    }

    [Fact]
    public void UnBloqueNegativoNoSeAcepta()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Crear().Reservar(-1));
    }
}

/// <summary>TA1.2: el flujo que lee el archivo entrega bloques, espera al freno y avisa los bytes.</summary>
public class FlujoConFrenoTests
{
    private readonly FakeTimeProvider _tiempo = new();

    [Fact]
    public async Task EntregaTodoEnBloquesYAvisaLosBytes()
    {
        var datos = new byte[200_000];
        Random.Shared.NextBytes(datos);
        var freno = new FrenoDeCopia(_tiempo, () => false, () => null);
        _tiempo.Advance(FrenoDeCopia.Arranque); // sin límite: no hay que esperar
        var avisados = new List<long>();
        await using var flujo = new FlujoConFreno(new MemoryStream(datos), freno, _tiempo, avisados.Add);
        var destino = new MemoryStream();

        var buffer = new byte[1024 * 1024];
        int leidos;
        while ((leidos = await flujo.ReadAsync(buffer, TestContext.Current.CancellationToken)) > 0)
        {
            Assert.True(leidos <= FlujoConFreno.Bloque);
            destino.Write(buffer, 0, leidos);
        }

        Assert.Equal(datos, destino.ToArray());
        Assert.Equal(datos.Length, avisados.Sum());
        Assert.Equal(datos.Length, flujo.Position);
        Assert.Equal(datos.Length, flujo.Length);
    }

    [Fact]
    public async Task EsperaLoQueDiceElFreno()
    {
        var freno = new FrenoDeCopia(_tiempo, () => false, () => null);
        freno.Empezar();
        await using var flujo = new FlujoConFreno(new MemoryStream(new byte[3 * FlujoConFreno.Bloque]), freno, _tiempo, _ => { });
        var buffer = new byte[FlujoConFreno.Bloque];

        Assert.Equal(FlujoConFreno.Bloque, await flujo.ReadAsync(buffer, TestContext.Current.CancellationToken)); // el primero sale ya
        var segundo = flujo.ReadAsync(buffer, TestContext.Current.CancellationToken).AsTask();
        Assert.False(segundo.IsCompleted); // espera al freno
        _tiempo.Advance(TimeSpan.FromMilliseconds(40));
        Assert.Equal(FlujoConFreno.Bloque, await segundo);
    }

    [Fact]
    public void TambienSePuedeLeerSinAsync()
    {
        var freno = new FrenoDeCopia(_tiempo, () => false, () => null);
        _tiempo.Advance(FrenoDeCopia.Arranque);
        using var flujo = new FlujoConFreno(new MemoryStream(new byte[10]), freno, _tiempo, _ => { });

        Assert.Equal(10, flujo.Read(new byte[100], 0, 100));
        Assert.Equal(0, flujo.Read(new byte[100], 0, 100));
        Assert.False(flujo.CanSeek);
        Assert.False(flujo.CanWrite);
        Assert.Throws<NotSupportedException>(() => flujo.Position = 0);
        Assert.Throws<NotSupportedException>(() => flujo.Write([1], 0, 1));
    }

    [Fact]
    public void AlCerrarseCierraElArchivo()
    {
        var interno = new MemoryStream(new byte[1]);
        var flujo = new FlujoConFreno(interno, new FrenoDeCopia(_tiempo, () => false, () => null), _tiempo, _ => { });

        flujo.Dispose();

        Assert.False(interno.CanRead);
    }
}
