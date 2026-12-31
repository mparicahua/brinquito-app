using System.Collections.Concurrent;
using System.Globalization;
using AdvancedSharpAdbClient;
using AdvancedSharpAdbClient.Models;
using Brinquito.Core.Modelo;
using Brinquito.Core.Puertos;
using AdbState = AdvancedSharpAdbClient.Models.DeviceState;
using DeviceState = Brinquito.Core.Modelo.DeviceState;

namespace Brinquito.Adb;

/// <summary>
/// <see cref="IDeviceManager"/> con AdvancedSharpAdbClient (design.md §1 y §5.1): lista los dispositivos, copia el
/// agente si cambió, lo lanza con <c>app_process</c>, crea <c>adb forward</c> y abre el socket.
/// </summary>
/// <remarks>
/// Se prueba en los equipos (docs/pruebas-hito1.md, P1). El canal y el protocolo se prueban sin ADB con un agente
/// falso en TCP.
/// </remarks>
public sealed class AdbDeviceManager : IDeviceManager
{
    private static readonly TimeSpan EsperaAgente = TimeSpan.FromSeconds(3);

    private readonly string _rutaAdb;
    private readonly Func<Stream> _abrirAgente;
    private readonly string _hashAgente;
    private readonly Action<string> _registro;
    private readonly AdbClient _cliente = new();
    private readonly ConcurrentDictionary<string, int?> _versiones = new();
    private bool _servidorIniciado;

    /// <param name="rutaAdb">Ruta de <c>adb.exe</c> (ver <see cref="AdbLocator"/>).</param>
    /// <param name="abrirAgente">Abre el jar del agente (en la app, un recurso incrustado).</param>
    /// <param name="hashAgente">SHA-256 del jar en hexadecimal, para copiarlo solo si cambió.</param>
    /// <param name="registro">Dónde anotar lo que pasa (la app lo guarda en un archivo).</param>
    public AdbDeviceManager(string rutaAdb, Func<Stream> abrirAgente, string hashAgente, Action<string>? registro = null)
    {
        _rutaAdb = rutaAdb;
        _abrirAgente = abrirAgente;
        _hashAgente = hashAgente.ToUpperInvariant();
        _registro = registro ?? (_ => { });
    }

    public async Task<IReadOnlyList<DeviceInfo>> ListDevicesAsync(CancellationToken cancellationToken)
    {
        await IniciarServidorAsync(cancellationToken).ConfigureAwait(false);
        var dispositivos = await _cliente.GetDevicesAsync(cancellationToken).ConfigureAwait(false);
        var lista = new List<DeviceInfo>();
        foreach (var d in dispositivos)
        {
            var estado = d.State switch
            {
                AdbState.Online => DeviceState.Ready,
                AdbState.Unauthorized or AdbState.Authorizing => DeviceState.Unauthorized,
                _ => DeviceState.Offline,
            };
            var version = estado == DeviceState.Ready ? await VersionAndroidAsync(d, cancellationToken).ConfigureAwait(false) : null;
            var modelo = string.IsNullOrEmpty(d.Model) ? d.Serial : d.Model.Replace('_', ' ');
            lista.Add(new DeviceInfo(d.Serial, modelo, version, estado));
        }

        return lista;
    }

    public async Task<IDeviceChannel> StartAgentAsync(string serial, CancellationToken cancellationToken)
    {
        var dispositivo = new DeviceData { Serial = serial, State = AdbState.Online };

        // Un agente viejo (de una conexión anterior) tendría ocupado el socket.
        await ShellAsync(AgentLaunch.KillCommand, dispositivo, cancellationToken).ConfigureAwait(false);
        await CopiarAgenteSiCambioAsync(dispositivo, cancellationToken).ConfigureAwait(false);

        var agente = new CancellationTokenSource();
        var escuchando = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var salida = new List<string>();
        var corrida = Task.Run(
            async () =>
            {
                try
                {
                    await _cliente.ExecuteRemoteCommandAsync(
                        AgentLaunch.StartCommand,
                        dispositivo,
                        linea =>
                        {
                            _registro("agente: " + linea);
                            lock (salida)
                            {
                                salida.Add(linea);
                            }

                            if (linea.Contains(AgentLaunch.ListeningLine, StringComparison.Ordinal))
                            {
                                escuchando.TrySetResult();
                            }

                            return true;
                        },
                        agente.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    // se detuvo a propósito
                }
#pragma warning disable CA1031 // Un fallo del shell se informa por el registro y por "escuchando".
                catch (Exception e)
#pragma warning restore CA1031
                {
                    _registro("agente terminó con error: " + e.Message);
                }
                finally
                {
                    escuchando.TrySetException(new InvalidOperationException(
                        "El agente se cerró al iniciar: " + string.Join(" / ", salida)));
                }
            },
            CancellationToken.None);

        try
        {
            await escuchando.Task.WaitAsync(EsperaAgente, cancellationToken).ConfigureAwait(false);
        }
        catch (TimeoutException)
        {
            // No llegó la línea (puede que ADB la retenga): se intenta conectar igual.
            _registro("No llegó la línea de escucha del agente; intento conectar igual.");
        }
        catch
        {
            await agente.CancelAsync().ConfigureAwait(false);
            agente.Dispose();
            throw;
        }

        var puerto = 0;

        async ValueTask Cerrar()
        {
            try
            {
                if (puerto != 0)
                {
                    await _cliente.RemoveForwardAsync(dispositivo, puerto, CancellationToken.None).ConfigureAwait(false);
                }
            }
#pragma warning disable CA1031 // Si el cable ya no está, quitar el forward puede fallar y no importa.
            catch (Exception)
#pragma warning restore CA1031
            {
            }

            await agente.CancelAsync().ConfigureAwait(false);
            await corrida.ConfigureAwait(false);
            agente.Dispose();
        }

        try
        {
            puerto = await _cliente.CreateForwardAsync(dispositivo, "tcp:0", "localabstract:" + AgentLaunch.SocketName, true, cancellationToken).ConfigureAwait(false);
            _registro($"forward tcp:{puerto} -> localabstract:{AgentLaunch.SocketName}");
            return await TcpDeviceChannel.ConectarAsync(puerto, Cerrar, cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            await Cerrar().ConfigureAwait(false);
            throw;
        }
    }

    private async Task IniciarServidorAsync(CancellationToken ct)
    {
        if (_servidorIniciado)
        {
            return;
        }

        var resultado = await AdbServer.Instance.StartServerAsync(_rutaAdb, false, ct).ConfigureAwait(false);
        _registro("servidor ADB: " + resultado);
        _servidorIniciado = true;
    }

    private async Task<int?> VersionAndroidAsync(DeviceData d, CancellationToken ct)
    {
        if (_versiones.TryGetValue(d.Serial, out var guardada))
        {
            return guardada;
        }

        var texto = await ShellAsync("getprop ro.build.version.release", d, ct).ConfigureAwait(false);
        int? version = int.TryParse(texto.Trim().Split('.')[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : null;
        _versiones[d.Serial] = version;
        return version;
    }

    private async Task CopiarAgenteSiCambioAsync(DeviceData d, CancellationToken ct)
    {
        var remoto = await ShellAsync($"sha256sum {AgentLaunch.RemoteJarPath} 2>/dev/null", d, ct).ConfigureAwait(false);
        if (remoto.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.ToUpperInvariant() == _hashAgente)
        {
            _registro("El agente del dispositivo ya está al día.");
            return;
        }

        using var sync = new SyncService(_cliente, d);
        var jar = _abrirAgente();
        await using (jar.ConfigureAwait(false))
        {
            await sync.PushAsync(jar, AgentLaunch.RemoteJarPath, UnixFileStatus.DefaultFileMode, DateTimeOffset.Now, null, false, ct).ConfigureAwait(false);
        }

        _registro("Copié el agente al dispositivo.");
    }

    private async Task<string> ShellAsync(string comando, DeviceData d, CancellationToken ct)
    {
        var salida = new System.Text.StringBuilder();
        await _cliente.ExecuteRemoteCommandAsync(comando, d, linea =>
        {
            salida.AppendLine(linea);
            return true;
        }, ct).ConfigureAwait(false);
        return salida.ToString();
    }
}
