namespace Brinquito.Core.Modelo;

/// <summary>Un dispositivo Android que ve ADB (RF-1.2, RF-1.3).</summary>
/// <param name="Serial">Número de serie de ADB.</param>
/// <param name="Model">Modelo, por ejemplo "23013PC75G".</param>
/// <param name="AndroidVersion">Versión mayor de Android, o <c>null</c> si aún no se conoce.</param>
/// <param name="State">Si ADB puede usarlo.</param>
public sealed record DeviceInfo(string Serial, string Model, int? AndroidVersion, DeviceState State);

/// <summary>Estado del dispositivo según ADB.</summary>
public enum DeviceState
{
    /// <summary>Autorizado: se puede usar.</summary>
    Ready = 0,

    /// <summary>Falta aceptar el aviso de depuración USB en el dispositivo (RF-1.3).</summary>
    Unauthorized = 1,

    /// <summary>Conectado pero sin responder.</summary>
    Offline = 2,
}
