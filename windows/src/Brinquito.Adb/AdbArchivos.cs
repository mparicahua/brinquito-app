using System.Text;
using AdvancedSharpAdbClient;
using AdvancedSharpAdbClient.Models;
using Brinquito.Core.Archivos;
using Brinquito.Core.Puertos;

namespace Brinquito.Adb;

/// <summary>
/// <see cref="IArchivosDelDispositivo"/> con AdvancedSharpAdbClient (specs/hito4-archivos.md §2.1): copia con el
/// servicio de sincronización de ADB (lo mismo que <c>adb push</c>) y usa comandos de shell para lo demás. Va por
/// conexiones propias con el servidor ADB, no por el canal del agente, para que la copia no frene el mouse.
/// </summary>
/// <remarks>Se prueba en los equipos (docs/probar-hito4.md). Los comandos se prueban en el núcleo (ComandoRemoto).</remarks>
public sealed class AdbArchivos : IArchivosDelDispositivo
{
    private const string Listo = "__brinquito_listo__";

    private readonly AdbClient _cliente;

    /// <param name="cliente">Cliente del servidor ADB; por defecto, el de la PC (127.0.0.1:5037).</param>
    public AdbArchivos(AdbClient? cliente = null) => _cliente = cliente ?? new AdbClient();

    public async Task<long?> EspacioLibreAsync(string serial, string carpeta, CancellationToken cancellationToken) =>
        ComandoRemoto.LeerEspacioLibre(await ShellAsync(serial, ComandoRemoto.EspacioLibre(carpeta), cancellationToken).ConfigureAwait(false));

    public async Task<IReadOnlyList<string>> NombresAsync(string serial, string carpeta, CancellationToken cancellationToken) =>
        ComandoRemoto.LeerNombres(await ShellAsync(serial, ComandoRemoto.Listar(carpeta), cancellationToken).ConfigureAwait(false));

    public Task CrearCarpetaAsync(string serial, string carpeta, CancellationToken cancellationToken) =>
        ShellQueDebeFuncionarAsync(serial, ComandoRemoto.CrearCarpeta(carpeta), cancellationToken);

    public async Task CopiarAsync(string serial, Stream origen, string destino, DateTimeOffset modificado, CancellationToken cancellationToken)
    {
        using var sync = new SyncService(_cliente, Equipo(serial));
        await sync.PushAsync(origen, destino, UnixFileStatus.DefaultFileMode, modificado, null, false, cancellationToken).ConfigureAwait(false);
    }

    public Task RenombrarAsync(string serial, string de, string a, CancellationToken cancellationToken) =>
        ShellQueDebeFuncionarAsync(serial, ComandoRemoto.Renombrar(de, a), cancellationToken);

    public Task BorrarAsync(string serial, string ruta, CancellationToken cancellationToken) =>
        ShellQueDebeFuncionarAsync(serial, ComandoRemoto.Borrar(ruta), cancellationToken);

    public async Task RegistrarAsync(string serial, string ruta, CancellationToken cancellationToken)
    {
        // En la tablet respondió "Result: Bundle[...]" (docs/pruebas-hito4.md, PA0.2b); otra cosa es un error.
        var salida = await ShellAsync(serial, ComandoRemoto.Registrar(ruta), cancellationToken).ConfigureAwait(false);
        if (!salida.Contains("Result:", StringComparison.Ordinal))
        {
            throw new IOException("scan_file no respondió lo esperado: " + salida.Trim());
        }
    }

    /// <summary>Ejecuta el comando y falla si no terminó bien (el shell de ADB no devuelve el código de salida).</summary>
    private async Task ShellQueDebeFuncionarAsync(string serial, string comando, CancellationToken cancellationToken)
    {
        var salida = await ShellAsync(serial, comando + " && echo " + Listo, cancellationToken).ConfigureAwait(false);
        if (!salida.Contains(Listo, StringComparison.Ordinal))
        {
            throw new IOException(salida.Trim().Length > 0 ? salida.Trim() : "El comando no terminó bien en el celular.");
        }
    }

    private async Task<string> ShellAsync(string serial, string comando, CancellationToken cancellationToken)
    {
        var salida = new StringBuilder();
        await _cliente.ExecuteRemoteCommandAsync(comando, Equipo(serial), linea =>
        {
            salida.AppendLine(linea);
            return true;
        }, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
        return salida.ToString();
    }

    private static DeviceData Equipo(string serial) => new() { Serial = serial, State = DeviceState.Online };
}
