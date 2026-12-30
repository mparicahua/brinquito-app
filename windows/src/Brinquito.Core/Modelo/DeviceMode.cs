namespace Brinquito.Core.Modelo;

/// <summary>
/// Estados de la máquina de modos (design.md §4.2). Entre paréntesis, el nombre que usa la especificación.
/// </summary>
public enum DeviceMode
{
    /// <summary>Sin agente conectado (SinDispositivo).</summary>
    NoDevice = 0,

    /// <summary>Agente conectado; el mouse está en la PC (Listo).</summary>
    Ready = 1,

    /// <summary>El mouse está en el dispositivo (EnDispositivo).</summary>
    OnDevice = 2,

    /// <summary>El salto está desactivado por el usuario (Pausado).</summary>
    Paused = 3,
}
