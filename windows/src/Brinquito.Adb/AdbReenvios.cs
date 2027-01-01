using System.Globalization;
using AdvancedSharpAdbClient;
using AdvancedSharpAdbClient.Models;
using Brinquito.Core.Localhost;
using Brinquito.Core.Puertos;

namespace Brinquito.Adb;

/// <summary>
/// <see cref="IPortForwarding"/> con AdvancedSharpAdbClient: el equivalente de <c>adb reverse</c> para compartir
/// <c>localhost</c> (RF-E4, ADR 0016). Nunca pisa un reenvío que ya exista (<c>norebind</c>).
/// </summary>
public sealed class AdbReenvios : IPortForwarding
{
    private readonly AdbClient _cliente;

    /// <param name="cliente">Cliente del servidor ADB; por defecto, el de la PC (127.0.0.1:5037).</param>
    public AdbReenvios(AdbClient? cliente = null) => _cliente = cliente ?? new AdbClient();

    public async Task<IReadOnlyList<ReenvioInverso>> ListarAsync(string serial, CancellationToken cancellationToken)
    {
        var lista = await _cliente.ListReverseForwardAsync(Equipo(serial), cancellationToken).ConfigureAwait(false);
        return [.. lista.Select(AReenvio)];
    }

    public Task CrearAsync(string serial, int puerto, CancellationToken cancellationToken) =>
        _cliente.CreateReverseForwardAsync(Equipo(serial), Tcp(puerto), Tcp(puerto), false, cancellationToken);

    public Task QuitarAsync(string serial, int puerto, CancellationToken cancellationToken) =>
        _cliente.RemoveReverseForwardAsync(Equipo(serial), Tcp(puerto), cancellationToken);

    /// <summary>
    /// En la lista de <c>reverse:list-forward</c>, ADB pone primero el lado del equipo y después el de la PC, y
    /// AdvancedSharpAdbClient los deja en <c>Local</c> y <c>Remote</c>.
    /// </summary>
    internal static ReenvioInverso AReenvio(ForwardData reenvio) => new(reenvio.Local, reenvio.Remote);

    private static string Tcp(int puerto) => "tcp:" + puerto.ToString(CultureInfo.InvariantCulture);

    private static DeviceData Equipo(string serial) => new() { Serial = serial, State = DeviceState.Online };
}
