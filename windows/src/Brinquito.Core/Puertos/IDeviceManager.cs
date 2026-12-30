using Brinquito.Core.Modelo;

namespace Brinquito.Core.Puertos;

/// <summary>
/// Puerto de salida hacia los dispositivos Android. Lo implementa el adaptador ADB
/// (<c>Brinquito.Adb</c>); en las pruebas del núcleo se usa un doble.
/// </summary>
public interface IDeviceManager
{
    /// <summary>Lista los dispositivos que ve ADB (RF-1.2, RF-1.3, RF-1.6).</summary>
    Task<IReadOnlyList<DeviceInfo>> ListDevicesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Copia el agente si cambió, lo inicia y abre el canal (design.md §5.1). Debe terminar en menos de 3 s (RF-1.4).
    /// </summary>
    Task<IDeviceChannel> StartAgentAsync(string serial, CancellationToken cancellationToken);
}
