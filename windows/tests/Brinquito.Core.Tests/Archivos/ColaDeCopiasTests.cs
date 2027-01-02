using Brinquito.Core.Archivos;
using Brinquito.Core.Puertos;
using Microsoft.Extensions.Time.Testing;

namespace Brinquito.Core.Tests.Archivos;

/// <summary>TA1.2: copiar, renombrar, registrar, cancelar, fallos y cola (RF-A3 a RF-A7).</summary>
public sealed class ColaDeCopiasTests
{
    private const string Carpeta = PlanDeCopia.CarpetaPorDefecto;
    private static readonly DateTimeOffset Fecha = new(2026, 8, 16, 21, 8, 43, TimeSpan.FromHours(-5));

    private readonly ArchivosFalsos _celular = new();
    private readonly Dictionary<string, byte[]> _pc = [];
    private readonly FakeTimeProvider _tiempo = new();
    private readonly List<string> _registro = [];
    private readonly ColaDeCopias _cola;

    public ColaDeCopiasTests()
    {
        var freno = new FrenoDeCopia(_tiempo, () => false, () => null);
        _cola = new ColaDeCopias(_celular, Abrir, freno, new SinEsperas(), _registro.Add);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task CopiaConNombreTemporalRenombraYRegistraEnLaGaleria() // RF-A3, R-A1
    {
        var pedido = Pedido(("foto.jpg", 1000));

        var resultado = await _cola.CopiarAsync(pedido, Ct);

        Assert.True(resultado.TodoBien);
        Assert.Equal(["foto.jpg"], resultado.Llegaron);
        Assert.Equal(_pc[@"C:\pc\foto.jpg"], _celular.Archivos[Carpeta + "/foto.jpg"]);
        Assert.False(_celular.Archivos.ContainsKey(Carpeta + "/.foto.jpg.brinquito"));
        Assert.Equal(Fecha, _celular.Fechas[Carpeta + "/.foto.jpg.brinquito"]); // RF-A3.3
        Assert.Equal([Carpeta + "/foto.jpg"], _celular.Registrados); // scan_file siempre, tras renombrar
        Assert.Contains(Carpeta, _celular.Carpetas);
        Assert.Equal("Llegó foto.jpg a Descargas/Brinquito en el POCO F5 Pro.", resultado.Texto());
    }

    [Fact]
    public async Task UnNombreRepetidoNoPisaElQueYaEstaba() // RF-A3.4
    {
        _celular.Archivos[Carpeta + "/foto.jpg"] = [9];

        var resultado = await _cola.CopiarAsync(Pedido(("foto.jpg", 10)), Ct);

        Assert.Equal(["foto (1).jpg"], resultado.Llegaron);
        Assert.Equal([9], _celular.Archivos[Carpeta + "/foto.jpg"]);
        Assert.True(_celular.Archivos.ContainsKey(Carpeta + "/foto (1).jpg"));
    }

    [Fact]
    public async Task CreaLasCarpetasDeUnaCarpetaSoltada() // RF-A3.5
    {
        _pc[@"C:\pc\Clases\a.pdf"] = [1, 2];
        var pedido = new PedidoDeCopia("poco", "POCO F5 Pro",
        [
            new ElementoLocal(@"C:\pc\Clases", "Clases", 0, Fecha, EsCarpeta: true),
            new ElementoLocal(@"C:\pc\Clases\a.pdf", "Clases/a.pdf", 2, Fecha),
            new ElementoLocal(@"C:\pc\Clases\Vacía", "Clases/Vacía", 0, Fecha, EsCarpeta: true),
        ]);

        var resultado = await _cola.CopiarAsync(pedido, Ct);

        Assert.Equal(["a.pdf"], resultado.Llegaron);
        Assert.Contains(Carpeta + "/Clases/Vacía", _celular.Carpetas);
        Assert.Equal([1, 2], _celular.Archivos[Carpeta + "/Clases/a.pdf"]);
    }

    [Fact]
    public async Task SinEspacioSuficienteNoCopiaNada() // RF-A5.2
    {
        _celular.Libre = 100L * 1024 * 1024; // 100 MB y el margen es de 200 MB

        var resultado = await _cola.CopiarAsync(Pedido(("video.mp4", 10)), Ct);

        Assert.Empty(_celular.Archivos);
        Assert.Empty(resultado.Llegaron);
        Assert.False(resultado.TodoBien);
        Assert.StartsWith("Faltan 100 MB de espacio en el POCO F5 Pro.", resultado.Texto(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task SiNoSeSabeElEspacioIgualCopia()
    {
        _celular.Libre = null;

        Assert.True((await _cola.CopiarAsync(Pedido(("a.txt", 1)), Ct)).TodoBien);
    }

    [Fact]
    public async Task UnArchivoQueNoSePuedeLeerSeSaltaYSeDice() // RF-A7.2
    {
        var pedido = Pedido(("a.txt", 1), ("bloqueado.xlsx", 1), ("c.txt", 1));
        _pc.Remove(@"C:\pc\bloqueado.xlsx"); // Abrir falla como un archivo en uso

        var resultado = await _cola.CopiarAsync(pedido, Ct);

        Assert.Equal(["a.txt", "c.txt"], resultado.Llegaron);
        Assert.Equal([new ArchivoQueFallo("bloqueado.xlsx", ColaDeCopias.NoSePudoLeer)], resultado.Fallaron);
        Assert.Equal("Llegaron 2 de 3 archivos a Descargas/Brinquito en el POCO F5 Pro. No llegó bloqueado.xlsx: no se pudo leer en la PC.", resultado.Texto());
    }

    [Fact]
    public async Task LosQueNoSeLeyeronAlRecorrerLasCarpetasTambienCuentan()
    {
        var pedido = Pedido(("a.txt", 1)) with { NoLeidos = ["secreto.txt"] };

        var resultado = await _cola.CopiarAsync(pedido, Ct);

        Assert.Equal(2, resultado.Total);
        Assert.Equal("secreto.txt", Assert.Single(resultado.Fallaron).Nombre);
    }

    [Fact]
    public async Task SiSeCortaElCableSeDetieneBorraElParcialYLoDice() // RF-A7.1
    {
        _celular.FallarAlCopiar = Carpeta + "/.b.mp4.brinquito";

        var resultado = await _cola.CopiarAsync(Pedido(("a.mp4", 1), ("b.mp4", 1), ("c.mp4", 1)), Ct);

        Assert.Equal(["a.mp4"], resultado.Llegaron);
        Assert.Equal(
            [new ArchivoQueFallo("b.mp4", ColaDeCopias.SeCorto), new ArchivoQueFallo("c.mp4", ColaDeCopias.NoSeCopio)],
            resultado.Fallaron);
        Assert.Contains(Carpeta + "/.b.mp4.brinquito", _celular.Borrados);
        Assert.False(_celular.Archivos.ContainsKey(Carpeta + "/c.mp4"));
        Assert.Equal(
            "Llegaron 1 de 3 archivos a Descargas/Brinquito en el POCO F5 Pro. No llegó b.mp4: se cortó la conexión con el celular. Tampoco llegó otro más.",
            resultado.Texto());
    }

    [Fact]
    public async Task SiNoSePuedePrepararLaCopiaLoDiceEnUnaFrase()
    {
        _celular.FallarAlListar = true;

        var resultado = await _cola.CopiarAsync(Pedido(("a.txt", 1)), Ct);

        Assert.Equal("No pude copiar al POCO F5 Pro: se cortó la conexión con el celular.", resultado.Texto());
        Assert.Contains(_registro, l => l.Contains("no pude preparar", StringComparison.Ordinal));
    }

    [Fact]
    public async Task SiFallaElRegistroEnLaGaleriaElArchivoIgualLlego()
    {
        _celular.FallarAlRegistrar = true;

        var resultado = await _cola.CopiarAsync(Pedido(("a.jpg", 1)), Ct);

        Assert.True(resultado.TodoBien);
        Assert.Contains(_registro, l => l.Contains("Galería", StringComparison.Ordinal));
    }

    [Fact]
    public async Task CancelarDetieneBorraElParcialYDejaLosQueYaLlegaron() // RF-A4.3
    {
        _celular.AntesDeCopiar = destino =>
        {
            if (destino.EndsWith(".b.mp4.brinquito", StringComparison.Ordinal))
            {
                _cola.Cancelar();
            }
        };

        var resultado = await _cola.CopiarAsync(Pedido(("a.mp4", 1), ("b.mp4", 1), ("c.mp4", 1)), Ct);

        Assert.True(resultado.Cancelada);
        Assert.Equal(["a.mp4"], resultado.Llegaron);
        Assert.Contains(Carpeta + "/.b.mp4.brinquito", _celular.Borrados);
        Assert.True(_celular.Archivos.ContainsKey(Carpeta + "/a.mp4"));
        Assert.False(_celular.Archivos.ContainsKey(Carpeta + "/b.mp4"));
        Assert.Equal("Cancelaste la copia. Llegaron 1 de 3 archivos a Descargas/Brinquito en el POCO F5 Pro.", resultado.Texto());
        Assert.False(_cola.Ocupada);
    }

    [Fact]
    public async Task BorraLosTemporalesQueQuedaronDeUnaCopiaAnterior()
    {
        _celular.Archivos[Carpeta + "/.viejo.mp4.brinquito"] = [1];
        _celular.Archivos[Carpeta + "/.oculto"] = [1];

        await _cola.CopiarAsync(Pedido(("a.txt", 1)), Ct);

        Assert.False(_celular.Archivos.ContainsKey(Carpeta + "/.viejo.mp4.brinquito"));
        Assert.True(_celular.Archivos.ContainsKey(Carpeta + "/.oculto"));
    }

    [Fact]
    public async Task VariosArchivosDanUnAvisoCorto() // RF-A4.4
    {
        var resultado = await _cola.CopiarAsync(Pedido(("a.jpg", 1), ("b.jpg", 1), ("c.jpg", 1)), Ct);

        Assert.Equal("Llegaron 3 archivos a Descargas/Brinquito en el POCO F5 Pro.", resultado.Texto());
    }

    [Fact]
    public async Task LaColaCopiaLosEnviosEnOrdenUnoALaVez() // RF-A6.2
    {
        var terminados = new List<ResultadoDeCopia>();
        var listos = new TaskCompletionSource();
        _cola.Termino += r =>
        {
            terminados.Add(r);
            if (terminados.Count == 2)
            {
                listos.SetResult();
            }
        };
        using var parar = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        var ejecutando = _cola.EjecutarAsync(parar.Token);

        _cola.Encolar(Pedido(("primero.txt", 1)));
        _cola.Encolar(Pedido(("segundo.txt", 1)));
        await listos.Task.WaitAsync(TimeSpan.FromSeconds(10), Ct);

        Assert.Equal(["primero.txt", "segundo.txt"], terminados.Select(t => t.Llegaron.Single()));
        Assert.Equal(0, _cola.EnEspera);
        await parar.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ejecutando);
    }

    [Fact]
    public async Task MientrasCopiaSeVeElAvance() // RF-A4.1
    {
        Avance? visto = null;
        var empezo = false;
        _cola.Empezo += _ => empezo = true;
        _celular.AntesDeCopiar = _ => visto = _cola.AvanceActual;

        await _cola.CopiarAsync(Pedido(("a.jpg", 10), ("b.jpg", 30)), Ct);

        Assert.True(empezo);
        Assert.NotNull(visto);
        Assert.Equal(40, visto.Total);
        Assert.Null(_cola.AvanceActual); // al terminar ya no hay avance
    }

    [Fact]
    public async Task UnEnvioVacioNoFalla()
    {
        var resultado = await _cola.CopiarAsync(new PedidoDeCopia("poco", "POCO F5 Pro", []), Ct);

        Assert.True(resultado.TodoBien);
        Assert.Empty(resultado.Llegaron);
    }

    [Fact]
    public void LosAvisosSinNadaQueLlegó()
    {
        Assert.Equal(
            "Cancelaste la copia. No llegó ningún archivo al POCO F5 Pro.",
            new ResultadoDeCopia("POCO F5 Pro", 2, [], [], Cancelada: true).Texto());
        Assert.Equal(
            "No llegó ningún archivo al POCO F5 Pro. No llegó a.txt: se cortó la conexión con el celular. Tampoco llegaron otros 2.",
            new ResultadoDeCopia("POCO F5 Pro", 3, [], [new("a.txt", ColaDeCopias.SeCorto), new("b.txt", "x"), new("c.txt", "x")]).Texto());
    }

    private PedidoDeCopia Pedido(params (string Nombre, int Tamano)[] archivos)
    {
        var elementos = new List<ElementoLocal>();
        foreach (var (nombre, tamano) in archivos)
        {
            var ruta = @"C:\pc\" + nombre;
            var datos = new byte[tamano];
            Random.Shared.NextBytes(datos);
            _pc[ruta] = datos;
            elementos.Add(new ElementoLocal(ruta, nombre, tamano, Fecha));
        }

        return new PedidoDeCopia("poco", "POCO F5 Pro", elementos);
    }

    private Stream Abrir(string ruta) =>
        _pc.TryGetValue(ruta, out var datos) ? new MemoryStream(datos) : throw new IOException("El archivo está en uso.");

    /// <summary>Un reloj que no espera: el freno ya se prueba aparte.</summary>
    private sealed class SinEsperas : TimeProvider
    {
        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period) =>
            System.CreateTimer(callback, state, TimeSpan.Zero, period);
    }

    /// <summary>El almacenamiento del celular en memoria.</summary>
    private sealed class ArchivosFalsos : IArchivosDelDispositivo
    {
        public Dictionary<string, byte[]> Archivos { get; } = new(StringComparer.OrdinalIgnoreCase);

        public Dictionary<string, DateTimeOffset> Fechas { get; } = [];

        public List<string> Carpetas { get; } = [];

        public List<string> Registrados { get; } = [];

        public List<string> Borrados { get; } = [];

        public long? Libre { get; set; } = 100L * 1024 * 1024 * 1024;

        public string? FallarAlCopiar { get; set; }

        public bool FallarAlListar { get; set; }

        public bool FallarAlRegistrar { get; set; }

        public Action<string>? AntesDeCopiar { get; set; }

        public Task<long?> EspacioLibreAsync(string serial, string carpeta, CancellationToken cancellationToken) => Task.FromResult(Libre);

        public Task<IReadOnlyList<string>> NombresAsync(string serial, string carpeta, CancellationToken cancellationToken)
        {
            if (FallarAlListar)
            {
                throw new InvalidOperationException("ADB se desconectó");
            }

            IReadOnlyList<string> nombres = [.. Archivos.Keys.Where(k => k.StartsWith(carpeta + "/", StringComparison.Ordinal)).Select(k => k[(carpeta.Length + 1)..].Split('/')[0]).Distinct()];
            return Task.FromResult(nombres);
        }

        public Task CrearCarpetaAsync(string serial, string carpeta, CancellationToken cancellationToken)
        {
            Carpetas.Add(carpeta);
            return Task.CompletedTask;
        }

        public async Task CopiarAsync(string serial, Stream origen, string destino, DateTimeOffset modificado, CancellationToken cancellationToken)
        {
            AntesDeCopiar?.Invoke(destino);
            cancellationToken.ThrowIfCancellationRequested();
            var memoria = new MemoryStream();
            await origen.CopyToAsync(memoria, cancellationToken);
            Archivos[destino] = memoria.ToArray();
            Fechas[destino] = modificado;
            if (destino == FallarAlCopiar)
            {
                throw new IOException("Se desconectó el cable");
            }
        }

        public Task RenombrarAsync(string serial, string de, string a, CancellationToken cancellationToken)
        {
            Archivos[a] = Archivos[de];
            Archivos.Remove(de);
            return Task.CompletedTask;
        }

        public Task BorrarAsync(string serial, string ruta, CancellationToken cancellationToken)
        {
            Borrados.Add(ruta);
            Archivos.Remove(ruta);
            return Task.CompletedTask;
        }

        public Task RegistrarAsync(string serial, string ruta, CancellationToken cancellationToken)
        {
            if (FallarAlRegistrar)
            {
                throw new InvalidOperationException("content: no encontrado");
            }

            Registrados.Add(ruta);
            return Task.CompletedTask;
        }
    }
}
