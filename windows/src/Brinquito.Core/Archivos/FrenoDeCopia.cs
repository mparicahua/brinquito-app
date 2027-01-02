namespace Brinquito.Core.Archivos;

/// <summary>
/// Cuida que copiar un archivo no trabe el mouse (R-A2, RNF-A2). En el POCO, un <c>adb push</c> a toda velocidad
/// trabó el mouse al empezar y luego fue bien (docs/pruebas-hito4.md, PA0.6). Por eso:
/// <list type="bullet">
/// <item>Arranque suave: los primeros <see cref="Arranque"/> la velocidad sube de <see cref="VelocidadInicial"/>
/// a <see cref="VelocidadPlena"/>; después no hay límite.</item>
/// <item>Con el mouse en el celular, si el latido pasa de <see cref="LatidoAlto"/>, la copia baja a
/// <see cref="VelocidadReducida"/> (la mitad de lo medido) hasta que el latido vuelve a menos de
/// <see cref="LatidoNormal"/> o el mouse vuelve a la PC.</item>
/// </list>
/// </summary>
public sealed class FrenoDeCopia
{
    public static readonly TimeSpan Arranque = TimeSpan.FromSeconds(2);
    public static readonly TimeSpan LatidoAlto = TimeSpan.FromMilliseconds(8);
    public static readonly TimeSpan LatidoNormal = TimeSpan.FromMilliseconds(5);

    /// <summary>Bytes por segundo al empezar.</summary>
    public const long VelocidadInicial = 2L * 1024 * 1024;

    /// <summary>Lo que dio <c>adb push</c> en el POCO (unos 30 MB/s, PA0.5).</summary>
    public const long VelocidadPlena = 30L * 1024 * 1024;

    /// <summary>Con el mouse en el celular y el latido alto.</summary>
    public const long VelocidadReducida = 15L * 1024 * 1024;

    private readonly TimeProvider _tiempo;
    private readonly Func<bool> _mouseEnCelular;
    private readonly Func<TimeSpan?> _ultimoLatido;
    private readonly Lock _cerrojo = new();
    private long _inicio;
    private TimeSpan _siguiente;

    /// <param name="tiempo">Reloj.</param>
    /// <param name="mouseEnCelular">¿El mouse está ahora en el celular?</param>
    /// <param name="ultimoLatido">Ida y vuelta del último latido, o <c>null</c> si no hay sesión.</param>
    public FrenoDeCopia(TimeProvider tiempo, Func<bool> mouseEnCelular, Func<TimeSpan?> ultimoLatido)
    {
        ArgumentNullException.ThrowIfNull(tiempo);
        ArgumentNullException.ThrowIfNull(mouseEnCelular);
        ArgumentNullException.ThrowIfNull(ultimoLatido);
        _tiempo = tiempo;
        _mouseEnCelular = mouseEnCelular;
        _ultimoLatido = ultimoLatido;
        _inicio = tiempo.GetTimestamp();
    }

    /// <summary>¿Está copiando más despacio porque el latido subió con el mouse en el celular?</summary>
    public bool Reducido { get; private set; }

    /// <summary>Empieza un envío: vuelve a hacer el arranque suave.</summary>
    public void Empezar()
    {
        lock (_cerrojo)
        {
            _inicio = _tiempo.GetTimestamp();
            _siguiente = TimeSpan.Zero;
            Reducido = false;
        }
    }

    /// <summary>Límite actual en bytes por segundo, o <c>null</c> si no hay.</summary>
    public long? Limite()
    {
        lock (_cerrojo)
        {
            ActualizarReducido();
            return LimiteEn(_tiempo.GetElapsedTime(_inicio));
        }
    }

    /// <summary>
    /// Se van a mandar <paramref name="bytes"/>: devuelve cuánto esperar antes, para no pasar del límite.
    /// </summary>
    public TimeSpan Reservar(int bytes)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(bytes);
        lock (_cerrojo)
        {
            ActualizarReducido();
            var ahora = _tiempo.GetElapsedTime(_inicio);
            if (LimiteEn(ahora) is not { } limite)
            {
                _siguiente = ahora;
                return TimeSpan.Zero;
            }

            var empieza = ahora > _siguiente ? ahora : _siguiente;
            _siguiente = empieza + TimeSpan.FromSeconds((double)bytes / limite);
            return empieza - ahora;
        }
    }

    private long? LimiteEn(TimeSpan desdeElInicio)
    {
        long? limite = desdeElInicio < Arranque
            ? VelocidadInicial + (long)((VelocidadPlena - VelocidadInicial) * (desdeElInicio / Arranque))
            : null;
        return Reducido ? Math.Min(limite ?? long.MaxValue, VelocidadReducida) : limite;
    }

    private void ActualizarReducido()
    {
        if (!_mouseEnCelular())
        {
            Reducido = false;
            return;
        }

        var latido = _ultimoLatido();
        if (latido > LatidoAlto)
        {
            Reducido = true;
        }
        else if (latido < LatidoNormal)
        {
            Reducido = false;
        }
    }
}
