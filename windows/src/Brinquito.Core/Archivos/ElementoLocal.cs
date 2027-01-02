namespace Brinquito.Core.Archivos;

/// <summary>
/// Un archivo o una carpeta de la PC que el usuario soltó o eligió (RF-A1, RF-A2), ya leído del disco por el
/// adaptador de Windows. El núcleo no toca el disco (ADR 0004).
/// </summary>
/// <param name="RutaLocal">Ruta completa en la PC, para abrirlo.</param>
/// <param name="RutaRelativa">
/// Ruta que tendrá dentro de la carpeta de destino, con <c>/</c>: <c>foto.jpg</c> para un archivo suelto y
/// <c>Clases/Semana 1/apuntes.pdf</c> para uno que venía dentro de la carpeta soltada <c>Clases</c> (RF-A3.5).
/// </param>
/// <param name="Tamano">Bytes (0 en una carpeta).</param>
/// <param name="Modificado">Fecha de modificación en la PC, que se conserva en el celular (RF-A3.3).</param>
/// <param name="EsCarpeta">Carpeta (se crea aunque esté vacía) o archivo.</param>
public sealed record ElementoLocal(string RutaLocal, string RutaRelativa, long Tamano, DateTimeOffset Modificado, bool EsCarpeta = false);
