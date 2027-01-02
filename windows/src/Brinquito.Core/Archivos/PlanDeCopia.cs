namespace Brinquito.Core.Archivos;

/// <summary>Un archivo que hay que copiar: de dónde, a qué nombre temporal y a qué nombre final (RF-A3).</summary>
/// <param name="RutaLocal">Ruta en la PC.</param>
/// <param name="Nombre">Nombre con el que se le muestra al usuario (el final, sin carpeta).</param>
/// <param name="Destino">Ruta final en el celular.</param>
/// <param name="Temporal">Ruta oculta en la misma carpeta mientras se copia (RF-A3.6).</param>
/// <param name="Tamano">Bytes.</param>
/// <param name="Modificado">Fecha de modificación que se conserva (RF-A3.3).</param>
public sealed record CopiaDeArchivo(string RutaLocal, string Nombre, string Destino, string Temporal, long Tamano, DateTimeOffset Modificado);

/// <summary>
/// Qué se crea y qué se copia en el celular para un envío (specs/hito4-archivos.md §2.2): carpetas, archivos con
/// su nombre temporal y final, y el total de bytes. Lógica pura.
/// </summary>
/// <param name="Carpetas">Carpetas a crear, de afuera hacia adentro; la primera es la de destino.</param>
/// <param name="Archivos">Archivos en el orden en que se copian.</param>
/// <param name="TotalBytes">Suma de los tamaños.</param>
public sealed record PlanDeCopia(IReadOnlyList<string> Carpetas, IReadOnlyList<CopiaDeArchivo> Archivos, long TotalBytes)
{
    /// <summary>Carpeta de destino en el celular (decidido por Mharco, pregunta 1): Descargas/Brinquito.</summary>
    public const string CarpetaPorDefecto = "/storage/emulated/0/Download/Brinquito";

    /// <summary>Cómo se llama esa carpeta para el usuario.</summary>
    public const string CarpetaParaElUsuario = "Descargas/Brinquito";

    /// <summary>Terminación de los archivos a medio copiar (RF-A3.6).</summary>
    public const string TerminacionTemporal = ".brinquito";

    /// <summary>
    /// Arma el plan. Un nombre que ya está en la carpeta de destino (o que se repite en el mismo envío) se guarda
    /// como <c>nombre (1).ext</c>, <c>nombre (2).ext</c>... (decidido por Mharco, pregunta 2). El almacenamiento del
    /// celular no distingue mayúsculas, así que <c>Foto.JPG</c> choca con <c>foto.jpg</c>.
    /// </summary>
    /// <param name="elementos">Lo soltado, ya leído del disco.</param>
    /// <param name="existentes">Nombres que ya hay en la carpeta de destino.</param>
    /// <param name="carpeta">Carpeta de destino, sin <c>/</c> al final.</param>
    public static PlanDeCopia Armar(IReadOnlyList<ElementoLocal> elementos, IEnumerable<string> existentes, string carpeta = CarpetaPorDefecto)
    {
        ArgumentNullException.ThrowIfNull(elementos);
        ArgumentNullException.ThrowIfNull(existentes);
        ArgumentException.ThrowIfNullOrWhiteSpace(carpeta);
        carpeta = carpeta.TrimEnd('/');

        var ocupados = new HashSet<string>(existentes, StringComparer.OrdinalIgnoreCase);
        var renombres = new Dictionary<string, string>(StringComparer.Ordinal); // raíz soltada → nombre final
        var carpetas = new List<string> { carpeta };
        var vistas = new HashSet<string>(StringComparer.Ordinal) { carpeta };
        var archivos = new List<CopiaDeArchivo>();
        long total = 0;

        foreach (var elemento in elementos)
        {
            var partes = Partes(elemento.RutaRelativa);
            if (partes.Length == 0)
            {
                continue;
            }

            var primero = partes[0];
            var raiz = Raiz(elemento, primero);
            if (!renombres.TryGetValue(raiz, out var primeroFinal))
            {
                var esCarpetaRaiz = partes.Length > 1 || elemento.EsCarpeta;
                primeroFinal = NombreLibre(primero, ocupados, esCarpetaRaiz);
                ocupados.Add(primeroFinal);
                renombres[raiz] = primeroFinal;
            }

            partes[0] = primeroFinal;
            var ruta = carpeta + "/" + string.Join('/', partes);
            var padre = carpeta;
            var hastaAqui = elemento.EsCarpeta ? partes.Length : partes.Length - 1;
            for (var i = 0; i < hastaAqui; i++)
            {
                padre += "/" + partes[i];
                if (vistas.Add(padre))
                {
                    carpetas.Add(padre);
                }
            }

            if (elemento.EsCarpeta)
            {
                continue;
            }

            var nombre = partes[^1];
            var directorio = ruta[..ruta.LastIndexOf('/')];
            archivos.Add(new CopiaDeArchivo(
                elemento.RutaLocal,
                nombre,
                ruta,
                directorio + "/." + nombre + TerminacionTemporal,
                elemento.Tamano,
                elemento.Modificado));
            total += elemento.Tamano;
        }

        return new PlanDeCopia(carpetas, archivos, total);
    }

    /// <summary>¿Es un archivo a medio copiar que quedó de antes (por ejemplo, si se cortó el cable)?</summary>
    public static bool EsTemporal(string nombre) =>
        nombre is not null && nombre.StartsWith('.') && nombre.EndsWith(TerminacionTemporal, StringComparison.Ordinal) && nombre.Length > TerminacionTemporal.Length + 1;

    /// <summary><c>foto.jpg</c> → <c>foto (1).jpg</c>, <c>foto (2).jpg</c>... hasta encontrar uno libre.</summary>
    internal static string NombreLibre(string nombre, IReadOnlySet<string> ocupados, bool esCarpeta)
    {
        if (!ocupados.Contains(nombre))
        {
            return nombre;
        }

        var punto = esCarpeta ? -1 : nombre.LastIndexOf('.');
        var (baseDelNombre, extension) = punto > 0 ? (nombre[..punto], nombre[punto..]) : (nombre, string.Empty);
        for (var n = 1; ; n++)
        {
            var candidato = $"{baseDelNombre} ({n}){extension}";
            if (!ocupados.Contains(candidato))
            {
                return candidato;
            }
        }
    }

    /// <summary>
    /// Qué se soltó: la ruta en la PC de la carpeta o el archivo de primer nivel. Dos cosas soltadas con el mismo nombre
    /// pero de lugares distintos (<c>C:\a\foto.jpg</c> y <c>C:\b\foto.jpg</c>) son raíces distintas.
    /// </summary>
    private static string Raiz(ElementoLocal elemento, string primero)
    {
        var local = elemento.RutaLocal.Replace('\\', '/');
        var relativa = elemento.RutaRelativa.Replace('\\', '/').Trim('/');
        var prefijo = local.EndsWith(relativa, StringComparison.Ordinal) ? local[..^relativa.Length] : local;
        return prefijo + primero;
    }

    private static string[] Partes(string rutaRelativa) =>
        rutaRelativa.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries)
            .Where(p => p is not "." and not "..")
            .ToArray();
}
