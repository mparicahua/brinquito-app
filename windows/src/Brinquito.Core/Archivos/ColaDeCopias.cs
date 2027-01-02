using System.Threading.Channels;
using Brinquito.Core.Puertos;

namespace Brinquito.Core.Archivos;

/// <summary>Lo que el usuario soltó o eligió, para un equipo (RF-A1, RF-A2).</summary>
/// <param name="Serial">Serie de ADB del equipo activo (hito E).</param>
/// <param name="NombreDelEquipo">"POCO F5 Pro", para los avisos.</param>
/// <param name="Elementos">Archivos y carpetas ya leídos del disco.</param>
/// <param name="NoLeidos">Nombres que no se pudieron leer al recorrer las carpetas (RF-A7.2).</param>
public sealed record PedidoDeCopia(string Serial, string NombreDelEquipo, IReadOnlyList<ElementoLocal> Elementos, IReadOnlyList<string>? NoLeidos = null);

/// <summary>Un archivo que no llegó y por qué, en palabras del usuario.</summary>
public sealed record ArchivoQueFallo(string Nombre, string Motivo);

/// <summary>Cómo terminó un envío, para el aviso de Windows (RF-A4.4, RF-A4.5).</summary>
/// <param name="NombreDelEquipo">"POCO F5 Pro".</param>
/// <param name="Total">Archivos que tenía el envío (incluye los que no se pudieron leer).</param>
/// <param name="Llegaron">Nombres de los que llegaron completos.</param>
/// <param name="Fallaron">Los que no llegaron, con el motivo.</param>
/// <param name="Cancelada">El usuario canceló (RF-A4.3).</param>
/// <param name="Problema">Frase si no se copió nada por un motivo general (por ejemplo, falta de espacio).</param>
public sealed record ResultadoDeCopia(
    string NombreDelEquipo,
    int Total,
    IReadOnlyList<string> Llegaron,
    IReadOnlyList<ArchivoQueFallo> Fallaron,
    bool Cancelada = false,
    string? Problema = null)
{
    /// <summary>Llegó todo, sin cancelar ni fallas.</summary>
    public bool TodoBien => !Cancelada && Problema is null && Fallaron.Count == 0;

    /// <summary>El aviso en una o dos frases (RF-A4.4, RF-A4.5).</summary>
    public string Texto()
    {
        if (Problema is not null)
        {
            return Problema;
        }

        var destino = $"{PlanDeCopia.CarpetaParaElUsuario} en el {NombreDelEquipo}";
        if (Cancelada)
        {
            return Llegaron.Count == 0
                ? $"Cancelaste la copia. No llegó ningún archivo al {NombreDelEquipo}."
                : $"Cancelaste la copia. Llegaron {Llegaron.Count} de {Total} archivos a {destino}.";
        }

        if (Fallaron.Count == 0)
        {
            return Llegaron.Count == 1 ? $"Llegó {Llegaron[0]} a {destino}." : $"Llegaron {Llegaron.Count} archivos a {destino}.";
        }

        var primero = Fallaron[0];
        var texto = Llegaron.Count == 0
            ? $"No llegó ningún archivo al {NombreDelEquipo}."
            : $"Llegaron {Llegaron.Count} de {Total} archivos a {destino}.";
        texto += $" No llegó {primero.Nombre}: {primero.Motivo}.";
        if (Fallaron.Count > 1)
        {
            texto += Fallaron.Count == 2 ? " Tampoco llegó otro más." : $" Tampoco llegaron otros {Fallaron.Count - 1}.";
        }

        return texto;
    }
}

/// <summary>
/// Copia los envíos al celular de uno en uno, en el orden en que llegan (RF-A6.2): crea la carpeta, revisa el
/// espacio (RF-A5.2), arma el <see cref="PlanDeCopia"/>, copia cada archivo con nombre temporal, lo renombra y
/// pide a Android que lo registre (RF-A3). Cancelar borra el archivo a medias (RF-A4.3); si se corta la conexión,
/// se detiene y lo dice (RF-A7.1). Lo que quedó a medias de antes se borra al empezar el siguiente envío.
/// </summary>
public sealed class ColaDeCopias
{
    /// <summary>Espacio que se deja libre en el celular (RF-A5.2).</summary>
    public const long Margen = 200L * 1024 * 1024;

    /// <summary>Motivo cuando un archivo de la PC no se puede leer (RF-A7.2).</summary>
    public const string NoSePudoLeer = "no se pudo leer en la PC";

    /// <summary>Motivo cuando se corta la conexión con el celular (RF-A7.1).</summary>
    public const string SeCorto = "se cortó la conexión con el celular";

    /// <summary>Motivo de los que quedaron sin copiar después del corte.</summary>
    public const string NoSeCopio = "la copia se detuvo antes";

    private static readonly TimeSpan LimiteParaBorrar = TimeSpan.FromSeconds(5);

    private readonly IArchivosDelDispositivo _dispositivo;
    private readonly Func<string, Stream> _abrir;
    private readonly FrenoDeCopia _freno;
    private readonly TimeProvider _tiempo;
    private readonly Action<string> _registro;
    private readonly Channel<PedidoDeCopia> _pedidos = Channel.CreateUnbounded<PedidoDeCopia>(new UnboundedChannelOptions { SingleReader = true });
    private readonly Lock _cerrojo = new();
    private CancellationTokenSource? _cancelarActual;
    private AvanceDeCopia? _avance;
    private int _enEspera;

    /// <param name="dispositivo">Archivos en el celular (ADB).</param>
    /// <param name="abrir">Abre un archivo de la PC para leerlo.</param>
    /// <param name="freno">Para no trabar el mouse (R-A2).</param>
    /// <param name="tiempo">Reloj.</param>
    /// <param name="registro">Dónde anotar lo que pasa (nunca el contenido de los archivos, RNF-A3).</param>
    public ColaDeCopias(IArchivosDelDispositivo dispositivo, Func<string, Stream> abrir, FrenoDeCopia freno, TimeProvider tiempo, Action<string>? registro = null)
    {
        ArgumentNullException.ThrowIfNull(dispositivo);
        ArgumentNullException.ThrowIfNull(abrir);
        ArgumentNullException.ThrowIfNull(freno);
        ArgumentNullException.ThrowIfNull(tiempo);
        _dispositivo = dispositivo;
        _abrir = abrir;
        _freno = freno;
        _tiempo = tiempo;
        _registro = registro ?? (_ => { });
    }

    /// <summary>Empezó un envío. Puede avisarse desde cualquier hilo.</summary>
    public event Action<PedidoDeCopia>? Empezo;

    /// <summary>Terminó un envío. Puede avisarse desde cualquier hilo.</summary>
    public event Action<ResultadoDeCopia>? Termino;

    /// <summary>Cómo va el envío actual, o <c>null</c> si no hay ninguno copiando archivos.</summary>
    public Avance? AvanceActual
    {
        get
        {
            lock (_cerrojo)
            {
                return _avance?.Actual();
            }
        }
    }

    /// <summary>¿Hay un envío en curso?</summary>
    public bool Ocupada
    {
        get
        {
            lock (_cerrojo)
            {
                return _cancelarActual is not null;
            }
        }
    }

    /// <summary>Envíos que esperan su turno (sin contar el actual).</summary>
    public int EnEspera => Volatile.Read(ref _enEspera);

    /// <summary>Pone un envío en la cola (RF-A6.2).</summary>
    public void Encolar(PedidoDeCopia pedido)
    {
        ArgumentNullException.ThrowIfNull(pedido);
        Interlocked.Increment(ref _enEspera);
        _pedidos.Writer.TryWrite(pedido);
    }

    /// <summary>Cancela el envío en curso (RF-A4.3). Los que esperan siguen en la cola.</summary>
    public void Cancelar()
    {
        lock (_cerrojo)
        {
            _cancelarActual?.Cancel();
        }
    }

    /// <summary>Atiende la cola hasta que se cancele <paramref name="cancellationToken"/>.</summary>
    public async Task EjecutarAsync(CancellationToken cancellationToken)
    {
        await foreach (var pedido in _pedidos.Reader.ReadAllAsync(cancellationToken).ConfigureAwait(false))
        {
            Interlocked.Decrement(ref _enEspera);
            var resultado = await CopiarAsync(pedido, cancellationToken).ConfigureAwait(false);
            Termino?.Invoke(resultado);
        }
    }

    /// <summary>Copia un envío y devuelve cómo terminó.</summary>
    public async Task<ResultadoDeCopia> CopiarAsync(PedidoDeCopia pedido, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(pedido);
        var llegaron = new List<string>();
        var fallaron = (pedido.NoLeidos ?? []).Select(n => new ArchivoQueFallo(n, NoSePudoLeer)).ToList();
        var total = pedido.Elementos.Count(e => !e.EsCarpeta) + fallaron.Count;
        var equipo = pedido.NombreDelEquipo;
        var serial = pedido.Serial;
        using var cancelar = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        lock (_cerrojo)
        {
            _cancelarActual = cancelar;
        }

        var ct = cancelar.Token;
        Empezo?.Invoke(pedido);
        try
        {
            var carpeta = PlanDeCopia.CarpetaPorDefecto;
            await _dispositivo.CrearCarpetaAsync(serial, carpeta, ct).ConfigureAwait(false);
            var nombres = await _dispositivo.NombresAsync(serial, carpeta, ct).ConfigureAwait(false);
            foreach (var viejo in nombres.Where(PlanDeCopia.EsTemporal))
            {
                await BorrarSinFallarAsync(serial, carpeta + "/" + viejo).ConfigureAwait(false);
            }

            var plan = PlanDeCopia.Armar(pedido.Elementos, nombres.Where(n => !PlanDeCopia.EsTemporal(n)), carpeta);
            var libre = await _dispositivo.EspacioLibreAsync(serial, carpeta, ct).ConfigureAwait(false);
            if (libre is { } bytesLibres && plan.TotalBytes + Margen > bytesLibres)
            {
                var faltan = Bytes.Texto(plan.TotalBytes + Margen - bytesLibres);
                return new ResultadoDeCopia(equipo, total, [], [], Problema: $"Faltan {faltan} de espacio en el {equipo}. No copié nada.");
            }

            foreach (var sub in plan.Carpetas.Skip(1))
            {
                await _dispositivo.CrearCarpetaAsync(serial, sub, ct).ConfigureAwait(false);
            }

            var avance = new AvanceDeCopia(_tiempo, plan.Archivos.Count, plan.TotalBytes);
            lock (_cerrojo)
            {
                _avance = avance;
            }

            _freno.Empezar();
            _registro($"archivos: copio {plan.Archivos.Count} ({Bytes.Texto(plan.TotalBytes)}) al {equipo}.");
            for (var i = 0; i < plan.Archivos.Count; i++)
            {
                var archivo = plan.Archivos[i];
                avance.EmpezarArchivo(archivo.Nombre);
                switch (await CopiarUnoAsync(serial, archivo, avance, cancelar).ConfigureAwait(false))
                {
                    case Paso.Llego:
                        llegaron.Add(archivo.Nombre);
                        await RegistrarSinFallarAsync(serial, archivo.Destino, ct).ConfigureAwait(false);
                        break;
                    case Paso.NoSePudoLeer:
                        fallaron.Add(new ArchivoQueFallo(archivo.Nombre, NoSePudoLeer));
                        break;
                    case Paso.Cancelado:
                        return new ResultadoDeCopia(equipo, total, llegaron, fallaron, Cancelada: true);
                    default:
                        fallaron.Add(new ArchivoQueFallo(archivo.Nombre, SeCorto));
                        fallaron.AddRange(plan.Archivos.Skip(i + 1).Select(a => new ArchivoQueFallo(a.Nombre, NoSeCopio)));
                        return new ResultadoDeCopia(equipo, total, llegaron, fallaron);
                }
            }

            return new ResultadoDeCopia(equipo, total, llegaron, fallaron);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new ResultadoDeCopia(equipo, total, llegaron, fallaron, Cancelada: true);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            _registro("archivos: no pude preparar la copia: " + e.Message);
            return new ResultadoDeCopia(equipo, total, llegaron, fallaron, Problema: $"No pude copiar al {equipo}: {SeCorto}.");
        }
        finally
        {
            lock (_cerrojo)
            {
                _cancelarActual = null;
                _avance = null;
            }
        }
    }

    private enum Paso
    {
        Llego,
        NoSePudoLeer,
        Cancelado,
        SeCorto,
    }

    private async Task<Paso> CopiarUnoAsync(string serial, CopiaDeArchivo archivo, AvanceDeCopia avance, CancellationTokenSource cancelar)
    {
        Stream origen;
        try
        {
            origen = _abrir(archivo.RutaLocal);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _registro($"archivos: no pude leer un archivo de la PC: {e.Message}");
            return Paso.NoSePudoLeer;
        }

        try
        {
            var flujo = new FlujoConFreno(origen, _freno, _tiempo, avance.Sumar);
            await using (flujo.ConfigureAwait(false))
            {
                await _dispositivo.CopiarAsync(serial, flujo, archivo.Temporal, archivo.Modificado, cancelar.Token).ConfigureAwait(false);
            }

            await _dispositivo.RenombrarAsync(serial, archivo.Temporal, archivo.Destino, cancelar.Token).ConfigureAwait(false);
            return Paso.Llego;
        }
        catch (OperationCanceledException) when (cancelar.IsCancellationRequested)
        {
            await BorrarSinFallarAsync(serial, archivo.Temporal).ConfigureAwait(false);
            return Paso.Cancelado;
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            _registro("archivos: se cortó la copia: " + e.Message);
            await BorrarSinFallarAsync(serial, archivo.Temporal).ConfigureAwait(false);
            return Paso.SeCorto;
        }
    }

    private async Task BorrarSinFallarAsync(string serial, string ruta)
    {
        using var limite = new CancellationTokenSource(LimiteParaBorrar, _tiempo);
        try
        {
            await _dispositivo.BorrarAsync(serial, ruta, limite.Token).ConfigureAwait(false);
        }
        catch (Exception e)
        {
            _registro("archivos: no pude borrar un archivo a medias (se borra en la próxima copia): " + e.Message);
        }
    }

    private async Task RegistrarSinFallarAsync(string serial, string ruta, CancellationToken ct)
    {
        try
        {
            await _dispositivo.RegistrarAsync(serial, ruta, ct).ConfigureAwait(false);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            _registro("archivos: no pude pedir que salga en la Galería: " + e.Message);
        }
    }
}
