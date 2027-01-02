namespace Brinquito.Core.Puertos;

/// <summary>
/// Archivos en el celular (specs/hito4-archivos.md §2.2). Lo implementa el adaptador ADB con el servicio de
/// sincronización de ADB y comandos de shell, en una conexión aparte del canal del agente, para que la copia no
/// frene los mensajes del mouse (§2.1). Las rutas son del celular, con <c>/storage/emulated/0/...</c>.
/// </summary>
public interface IArchivosDelDispositivo
{
    /// <summary>Bytes libres en la partición de la carpeta, o <c>null</c> si no se pudo saber.</summary>
    Task<long?> EspacioLibreAsync(string serial, string carpeta, CancellationToken cancellationToken);

    /// <summary>Nombres que hay en la carpeta (vacío si no existe).</summary>
    Task<IReadOnlyList<string>> NombresAsync(string serial, string carpeta, CancellationToken cancellationToken);

    /// <summary>Crea la carpeta y las de arriba si faltan.</summary>
    Task CrearCarpetaAsync(string serial, string carpeta, CancellationToken cancellationToken);

    /// <summary>Copia el contenido a <paramref name="destino"/> con esa fecha de modificación (RF-A3.3).</summary>
    Task CopiarAsync(string serial, Stream origen, string destino, DateTimeOffset modificado, CancellationToken cancellationToken);

    /// <summary>Renombra un archivo (del nombre temporal al final, RF-A3.6).</summary>
    Task RenombrarAsync(string serial, string de, string a, CancellationToken cancellationToken);

    /// <summary>Borra un archivo; no falla si no existe.</summary>
    Task BorrarAsync(string serial, string ruta, CancellationToken cancellationToken);

    /// <summary>Pide a Android que registre el archivo para que salga en la Galería (RF-A3.2, R-A1).</summary>
    Task RegistrarAsync(string serial, string ruta, CancellationToken cancellationToken);
}
