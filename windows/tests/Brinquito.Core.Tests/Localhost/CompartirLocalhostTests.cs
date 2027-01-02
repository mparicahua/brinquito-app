using Brinquito.Core.Localhost;
using Brinquito.Core.Modelo;
using Brinquito.Core.Puertos;
using Microsoft.Extensions.Time.Testing;

namespace Brinquito.Core.Tests.Localhost;

/// <summary>Compartir, reponer y quitar puertos en los equipos (RF-E4).</summary>
public sealed class CompartirLocalhostTests
{
    private static readonly DeviceInfo Poco = new("poco", "23013PC75G", 15, DeviceState.Ready, "POCO F5 Pro");
    private static readonly DeviceInfo Tablet = new("tablet", "SM-X520", 14, DeviceState.Ready, "Galaxy Tab S10 FE");

    private readonly ReenviosFalsos _adb = new();
    private readonly FakeTimeProvider _tiempo = new();
    private readonly CompartirLocalhost _localhost;

    public CompartirLocalhostTests() => _localhost = new CompartirLocalhost(_adb, _tiempo);

    private CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task CompartePuertosEnTodosLosEquiposConectados() // RF-E4.2
    {
        _localhost.PonerEquipos([Poco, Tablet, new DeviceInfo("x", "x", null, DeviceState.Unauthorized)]);
        _localhost.PonerPuertos([5500]);

        await _localhost.RevisarAsync(Ct);

        Assert.Equal(["tcp:5500"], _adb.De("poco"));
        Assert.Equal(["tcp:5500"], _adb.De("tablet"));
        Assert.False(_adb.Hay.ContainsKey("x"));
        var estado = Assert.Single(_localhost.Estados);
        Assert.Equal(["POCO F5 Pro", "Galaxy Tab S10 FE"], estado.Equipos);
        Assert.Empty(estado.Avisos);
    }

    [Fact]
    public async Task LosReponeSiADBLosPierde() // RF-E4.4
    {
        _localhost.PonerEquipos([Poco]);
        _localhost.PonerPuertos([5500]);
        await _localhost.RevisarAsync(Ct);

        _adb.Hay["poco"].Clear(); // se desconectó el cable o se reinició el servidor ADB
        await _localhost.RevisarAsync(Ct);

        Assert.Equal(["tcp:5500"], _adb.De("poco"));
        Assert.Equal(2, _adb.Creados);
    }

    [Fact]
    public async Task DejarDeCompartirQuitaSoloLoPropio() // RF-E4.3, RF-E4.6
    {
        _adb.Hay["poco"] = [new("tcp:8081", "tcp:8081")]; // de React Native, no está en la lista
        _localhost.PonerEquipos([Poco]);
        _localhost.PonerPuertos([5500]);
        await _localhost.RevisarAsync(Ct);

        _localhost.PonerPuertos([]);
        await _localhost.RevisarAsync(Ct);

        Assert.Equal(["tcp:8081"], _adb.De("poco"));
        Assert.Empty(_localhost.Estados);
    }

    [Fact]
    public async Task UnConflictoSeAvisaYNoSeToca() // RF-E4.5
    {
        _adb.Hay["poco"] = [new("tcp:5500", "tcp:9000")];
        _localhost.PonerEquipos([Poco]);
        _localhost.PonerPuertos([5500]);

        await _localhost.RevisarAsync(Ct);

        Assert.Equal(new ReenvioInverso("tcp:5500", "tcp:9000"), Assert.Single(_adb.Hay["poco"]));
        var estado = Assert.Single(_localhost.Estados);
        Assert.Empty(estado.Equipos);
        Assert.Equal(["5500: ya lo usa otra herramienta en el POCO F5 Pro"], estado.Avisos);
    }

    [Fact]
    public async Task UnErrorEnUnEquipoNoFrenaALosDemasYSeReintenta() // RF-E4.8
    {
        _adb.FallaAlCrear.Add(("poco", 3000));
        _localhost.PonerEquipos([Poco, Tablet]);
        _localhost.PonerPuertos([3000]);

        await _localhost.RevisarAsync(Ct);

        Assert.Equal(["tcp:3000"], _adb.De("tablet"));
        var estado = Assert.Single(_localhost.Estados);
        Assert.Equal(["Galaxy Tab S10 FE"], estado.Equipos);
        Assert.Equal(["3000: el POCO F5 Pro no dejó abrir el puerto"], estado.Avisos);

        _adb.FallaAlCrear.Clear();
        await _localhost.RevisarAsync(Ct);
        Assert.Equal(["tcp:3000"], _adb.De("poco"));
        Assert.Empty(Assert.Single(_localhost.Estados).Avisos);
    }

    [Fact]
    public async Task UnEquipoQueNoRespondeNoFrenaALosDemas()
    {
        _adb.FallaAlListar.Add("poco");
        _localhost.PonerEquipos([Poco, Tablet]);
        _localhost.PonerPuertos([5500]);

        await _localhost.RevisarAsync(Ct);

        Assert.Equal(["tcp:5500"], _adb.De("tablet"));
    }

    [Fact]
    public async Task AlSalirQuitaLoPropioDeTodosLosEquipos() // RF-E4.6
    {
        _adb.Hay["tablet"] = [new("tcp:8081", "tcp:8081")];
        _localhost.PonerEquipos([Poco, Tablet]);
        _localhost.PonerPuertos([5500, 3000]);
        await _localhost.RevisarAsync(Ct);

        await _localhost.QuitarLosPropiosAsync(Ct);

        Assert.Empty(_adb.De("poco"));
        Assert.Equal(["tcp:8081"], _adb.De("tablet"));
    }

    [Fact]
    public async Task UnEquipoQueSeVaSaleDeLosEstados()
    {
        _localhost.PonerEquipos([Poco, Tablet]);
        _localhost.PonerPuertos([5500]);
        await _localhost.RevisarAsync(Ct);

        _localhost.PonerEquipos([Tablet]);
        await _localhost.RevisarAsync(Ct);

        Assert.Equal(["Galaxy Tab S10 FE"], Assert.Single(_localhost.Estados).Equipos);
        Assert.Equal(1, _adb.Listados["poco"]); // ya no se le pregunta al que no está
    }

    [Fact]
    public async Task AvisaCuandoCambianLosEstados()
    {
        var avisos = 0;
        _localhost.EstadosCambiados += () => avisos++;
        _localhost.PonerEquipos([Poco]);
        _localhost.PonerPuertos([5500]);

        await _localhost.RevisarAsync(Ct);
        await _localhost.RevisarAsync(Ct);

        Assert.Equal(1, avisos);
    }

    [Fact]
    public async Task ElCicloRevisaCadaCincoSegundosYAlDespertarlo() // RF-E4.4
    {
        _localhost.PonerEquipos([Poco]);
        using var parar = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        var corrida = _localhost.EjecutarAsync(parar.Token);
        await Esperar(() => _adb.Listados.GetValueOrDefault("poco") == 1);

        _localhost.PonerPuertos([5500]); // despierta sin esperar los 5 s
        await Esperar(() => _adb.De("poco").Count == 1);

        _adb.Hay["poco"].Clear();
        await Esperar(() =>
        {
            _tiempo.Advance(CompartirLocalhost.Intervalo);
            return _adb.De("poco").Count == 1;
        });

        await parar.CancelAsync();
        await corrida;
    }

    [Theory]
    [InlineData(false, EscuchaEnPc.Si, "localhost:5500")]
    [InlineData(true, EscuchaEnPc.Si, "localhost:5500 · en POCO F5 Pro y Galaxy Tab S10 FE")]
    [InlineData(true, EscuchaEnPc.Nada, "localhost:5500 · nada escucha en la PC")]
    [InlineData(true, EscuchaEnPc.SoloIpv6, "localhost:5500 · escucha solo en IPv6; arráncalo con 127.0.0.1")]
    public void TextoDelMenu(bool compartido, EscuchaEnPc escucha, string esperado) // RF-E4.1, RF-E4.7
    {
        var estado = new EstadoDePuerto(5500, ["POCO F5 Pro", "Galaxy Tab S10 FE"], []);

        Assert.Equal(esperado, CompartirLocalhost.TextoDelMenu(5500, compartido, estado, escucha));
    }

    [Fact]
    public void TextoDelMenuSinEquiposTodavia() =>
        Assert.Equal("localhost:5500 · esperando un equipo", CompartirLocalhost.TextoDelMenu(5500, true, null, EscuchaEnPc.Si));

    private static async Task Esperar(Func<bool> condicion)
    {
        for (var i = 0; i < 400 && !condicion(); i++)
        {
            await Task.Delay(5, TestContext.Current.CancellationToken);
        }

        Assert.True(condicion());
    }

    private sealed class ReenviosFalsos : IPortForwarding
    {
        private readonly Lock _cerrojo = new();

        public Dictionary<string, List<ReenvioInverso>> Hay { get; } = [];

        public HashSet<(string, int)> FallaAlCrear { get; } = [];

        public HashSet<string> FallaAlListar { get; } = [];

        public Dictionary<string, int> Listados { get; } = [];

        public int Creados { get; private set; }

        public List<string> De(string serial)
        {
            lock (_cerrojo)
            {
                return Hay.TryGetValue(serial, out var l) ? [.. l.Select(r => r.EnEquipo)] : [];
            }
        }

        public Task<IReadOnlyList<ReenvioInverso>> ListarAsync(string serial, CancellationToken cancellationToken)
        {
            lock (_cerrojo)
            {
                Listados[serial] = Listados.GetValueOrDefault(serial) + 1;
                if (FallaAlListar.Contains(serial))
                {
                    throw new InvalidOperationException("device offline");
                }

                return Task.FromResult<IReadOnlyList<ReenvioInverso>>(Hay.TryGetValue(serial, out var l) ? [.. l] : []);
            }
        }

        public Task CrearAsync(string serial, int puerto, CancellationToken cancellationToken)
        {
            lock (_cerrojo)
            {
                if (FallaAlCrear.Contains((serial, puerto)))
                {
                    throw new InvalidOperationException("cannot bind listener");
                }

                if (!Hay.TryGetValue(serial, out var l))
                {
                    Hay[serial] = l = [];
                }

                l.Add(new($"tcp:{puerto}", $"tcp:{puerto}"));
                Creados++;
                return Task.CompletedTask;
            }
        }

        public Task QuitarAsync(string serial, int puerto, CancellationToken cancellationToken)
        {
            lock (_cerrojo)
            {
                Hay[serial].RemoveAll(r => r.EnEquipo == $"tcp:{puerto}");
                return Task.CompletedTask;
            }
        }
    }
}
