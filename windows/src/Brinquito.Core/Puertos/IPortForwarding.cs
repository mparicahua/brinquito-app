using Brinquito.Core.Localhost;

namespace Brinquito.Core.Puertos;

/// <summary>
/// Reenvíos inversos de ADB (<c>adb reverse</c>) en un equipo (RF-E4, ADR 0016). Lo implementa el adaptador ADB.
/// </summary>
public interface IPortForwarding
{
    /// <summary>Los reenvíos inversos que hay ahora en el equipo, de cualquier herramienta.</summary>
    Task<IReadOnlyList<ReenvioInverso>> ListarAsync(string serial, CancellationToken cancellationToken);

    /// <summary>Crea <c>tcp:P</c> → <c>tcp:P</c> sin pisar uno que ya exista (<c>norebind</c>).</summary>
    Task CrearAsync(string serial, int puerto, CancellationToken cancellationToken);

    /// <summary>Quita el reenvío inverso de <c>tcp:P</c> en el equipo.</summary>
    Task QuitarAsync(string serial, int puerto, CancellationToken cancellationToken);
}
