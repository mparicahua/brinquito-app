using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using AdvancedSharpAdbClient;
using AdvancedSharpAdbClient.Exceptions;
using AdvancedSharpAdbClient.Models;
using Brinquito.Core.Localhost;

namespace Brinquito.Adb.Tests;

/// <summary>
/// TE2.1: <see cref="AdbReenvios"/> contra un servidor ADB falso en un socket de verdad: qué pide a ADB para listar,
/// crear sin pisar y quitar reenvíos inversos (RF-E4, ADR 0016).
/// </summary>
public sealed class ReenviosConAdbFalsoTests : IDisposable
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;
    private readonly AdbFalso _adb = new();
    private readonly AdbReenvios _reenvios;

    public ReenviosConAdbFalsoTests() => _reenvios = new AdbReenvios(new AdbClient(_adb.Direccion));

    public void Dispose() => _adb.Dispose();

    [Fact]
    public async Task ListaConElLadoDelEquipoPrimero()
    {
        _adb.Hay.Add(("tcp:5500", "tcp:5500"));
        _adb.Hay.Add(("tcp:8081", "tcp:9000"));

        var lista = await _reenvios.ListarAsync("35c3c100", _ct);

        Assert.Equal([new ReenvioInverso("tcp:5500", "tcp:5500"), new ReenvioInverso("tcp:8081", "tcp:9000")], lista);
        Assert.Equal(["host:transport:35c3c100", "reverse:list-forward"], _adb.Pedidos);
    }

    [Fact]
    public async Task CreaSinPisar()
    {
        await _reenvios.CrearAsync("35c3c100", 5500, _ct);

        Assert.Equal(["host:transport:35c3c100", "reverse:forward:norebind:tcp:5500;tcp:5500"], _adb.Pedidos);
        Assert.Contains(("tcp:5500", "tcp:5500"), _adb.Hay);
    }

    [Fact]
    public async Task SiYaExisteADBSeQuejaYNoSeCambia()
    {
        _adb.Hay.Add(("tcp:5500", "tcp:9000"));

        await Assert.ThrowsAsync<AdbException>(() => _reenvios.CrearAsync("35c3c100", 5500, _ct));

        Assert.Equal(("tcp:5500", "tcp:9000"), Assert.Single(_adb.Hay));
    }

    [Fact]
    public async Task Quita()
    {
        _adb.Hay.Add(("tcp:5500", "tcp:5500"));

        await _reenvios.QuitarAsync("35c3c100", 5500, _ct);

        Assert.Empty(_adb.Hay);
        Assert.Equal("reverse:killforward:tcp:5500", _adb.Pedidos[^1]);
    }

    [Fact]
    public void LeeElLadoDelEquipoDeLocal() =>
        Assert.Equal(new ReenvioInverso("tcp:1", "tcp:2"), AdbReenvios.AReenvio(new ForwardData("UsbFfs", "tcp:1", "tcp:2")));

    /// <summary>
    /// Lo justo del protocolo del servidor ADB (cada pedido es 4 dígitos hexadecimales con el largo y el texto; la
    /// respuesta es <c>OKAY</c> o <c>FAIL</c> con un mensaje) para las cuatro llamadas de <see cref="AdbReenvios"/>.
    /// </summary>
    private sealed class AdbFalso : IDisposable
    {
        private readonly TcpListener _servidor = new(IPAddress.Loopback, 0);
        private readonly CancellationTokenSource _parar = new();
        private readonly Task _atender;

        public AdbFalso()
        {
            _servidor.Start();
            _atender = Task.Run(AtenderAsync);
        }

        public List<(string EnEquipo, string EnPc)> Hay { get; } = [];

        public List<string> Pedidos { get; } = [];

        public EndPoint Direccion => _servidor.LocalEndpoint;

        public void Dispose()
        {
            _parar.Cancel();
            _servidor.Dispose();
            try
            {
                _atender.Wait(TimeSpan.FromSeconds(1));
            }
            catch (AggregateException)
            {
            }

            _parar.Dispose();
        }

        private static byte[] Texto(string t) => Encoding.ASCII.GetBytes(t.Length.ToString("X4", CultureInfo.InvariantCulture) + t);

        private async Task AtenderAsync()
        {
            while (!_parar.IsCancellationRequested)
            {
                Socket cliente;
                try
                {
                    cliente = await _servidor.AcceptSocketAsync(_parar.Token);
                }
                catch (Exception e) when (e is OperationCanceledException or SocketException or ObjectDisposedException)
                {
                    return;
                }

                using (cliente)
                {
                    await using var flujo = new NetworkStream(cliente);
                    while (await LeerPedidoAsync(flujo) is { } pedido)
                    {
                        lock (Pedidos)
                        {
                            Pedidos.Add(pedido);
                        }

                        if (!await ResponderAsync(flujo, pedido))
                        {
                            break;
                        }
                    }
                }
            }
        }

        /// <summary>Contesta; devuelve falso cuando el servidor cierra la conexión después de contestar.</summary>
        private async Task<bool> ResponderAsync(NetworkStream flujo, string pedido)
        {
            byte[] okay = "OKAY"u8.ToArray();
            if (pedido.StartsWith("host:transport:", StringComparison.Ordinal))
            {
                await flujo.WriteAsync(okay, _parar.Token);
                return true;
            }

            if (pedido == "reverse:list-forward")
            {
                var lista = string.Concat(Hay.Select(h => $"UsbFfs {h.EnEquipo} {h.EnPc}\n"));
                await flujo.WriteAsync(okay, _parar.Token);
                await flujo.WriteAsync(Texto(lista), _parar.Token);
                return false;
            }

            const string crear = "reverse:forward:norebind:";
            if (pedido.StartsWith(crear, StringComparison.Ordinal))
            {
                var partes = pedido[crear.Length..].Split(';');
                if (Hay.Exists(h => h.EnEquipo == partes[0]))
                {
                    await flujo.WriteAsync("FAIL"u8.ToArray(), _parar.Token);
                    await flujo.WriteAsync(Texto("cannot rebind existing socket"), _parar.Token);
                    return false;
                }

                Hay.Add((partes[0], partes[1]));
                await flujo.WriteAsync(okay, _parar.Token);
                await flujo.WriteAsync(okay, _parar.Token);
                return false;
            }

            const string quitar = "reverse:killforward:";
            if (pedido.StartsWith(quitar, StringComparison.Ordinal))
            {
                Hay.RemoveAll(h => h.EnEquipo == pedido[quitar.Length..]);
                await flujo.WriteAsync(okay, _parar.Token);
                return false;
            }

            await flujo.WriteAsync("FAIL"u8.ToArray(), _parar.Token);
            await flujo.WriteAsync(Texto("unknown"), _parar.Token);
            return false;
        }

        private async Task<string?> LeerPedidoAsync(NetworkStream flujo)
        {
            var largo = new byte[4];
            try
            {
                await flujo.ReadExactlyAsync(largo, _parar.Token);
            }
            catch (EndOfStreamException)
            {
                return null;
            }

            var texto = new byte[int.Parse(Encoding.ASCII.GetString(largo), NumberStyles.HexNumber, CultureInfo.InvariantCulture)];
            await flujo.ReadExactlyAsync(texto, _parar.Token);
            return Encoding.ASCII.GetString(texto);
        }
    }
}
