namespace Brinquito.Core.Puertos;

/// <summary>
/// Puerto hacia el portapapeles de la PC (hito 3, design.md §12.3). Lo implementa el adaptador de Windows con
/// <c>AddClipboardFormatListener</c>; en las pruebas, un doble.
/// </summary>
public interface ILocalClipboard
{
    /// <summary>
    /// Cambió el portapapeles de la PC: el texto (o <c>null</c> si no es texto) y si el programa que copió lo marcó
    /// para no compartirlo (RF-16.1).
    /// </summary>
    event Action<string?, bool>? TextoCambiado;

    /// <summary>Pone <paramref name="texto"/> en el portapapeles de la PC. No bloquea ni lanza (arquitectura.md §5).</summary>
    void Escribir(string texto);
}
