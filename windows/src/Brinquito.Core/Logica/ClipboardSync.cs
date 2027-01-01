using System.Text;
using Brinquito.Core.Protocolo;

namespace Brinquito.Core.Logica;

/// <summary>
/// Lado de la PC del portapapeles, con la opción A de RF-14 (al cruzar; design.md §12, ADR 0013): guarda lo último
/// que se copió en Windows, decide si hay que mandarlo al saltar y si hay que escribir en Windows lo que llega del
/// celular. Recuerda el último texto que tienen los dos lados para no mandar ni escribir dos veces lo mismo.
/// </summary>
/// <remarks>
/// Lógica pura y segura entre hilos: Windows avisa en el hilo de la interfaz, el salto llega desde el controlador y
/// la respuesta del agente desde el hilo de la conexión. Nunca guarda el texto en el registro (RNF-8).
/// </remarks>
public sealed class ClipboardSync
{
    private readonly Lock _candado = new();
    private string? _enLaPc;
    private bool _privado;
    private string? _sincronizado;
    private string? _aviso;
    private bool _activo = true;

    /// <summary>Cambió <see cref="Aviso"/>. Se avisa fuera del candado.</summary>
    public event Action<string?>? AvisoCambiado;

    /// <summary>Compartir portapapeles, del menú del icono (RF-16.4). Apagado, no se manda ni se escribe nada.</summary>
    public bool Activo
    {
        get
        {
            lock (_candado)
            {
                return _activo;
            }
        }

        set
        {
            lock (_candado)
            {
                _activo = value;
            }
        }
    }

    /// <summary>Una frase sobre el último portapapeles que no pasó (RF-15.3, RF-16, RF-17), o <c>null</c>.</summary>
    public string? Aviso
    {
        get
        {
            lock (_candado)
            {
                return _aviso;
            }
        }
    }

    /// <summary>
    /// Windows avisó que cambió su portapapeles. <paramref name="texto"/> es <c>null</c> si lo copiado no es texto;
    /// <paramref name="privado"/> dice si el programa que copió lo marcó para no compartirlo (RF-16.1).
    /// </summary>
    public void CopiadoEnLaPc(string? texto, bool privado)
    {
        lock (_candado)
        {
            _enLaPc = texto is null ? null : AUnix(texto);
            _privado = privado;
        }
    }

    /// <summary>Al saltar al celular: el mensaje que hay que mandar antes de las teclas, o <c>null</c> (RF-14.1).</summary>
    public Portapapeles? AlSaltar()
    {
        Portapapeles? mensaje = null;
        string? aviso;
        lock (_candado)
        {
            aviso = _aviso;
            if (!_activo || _enLaPc is null || _enLaPc == _sincronizado)
            {
                return null;
            }

            if (_privado)
            {
                aviso = "No mandé lo copiado al celular: el programa lo marcó como privado.";
            }
            else if (Encoding.UTF8.GetByteCount(_enLaPc) > Portapapeles.MaximoBytes)
            {
                aviso = "Lo copiado en la PC es muy grande (más de 256 KB): no lo mandé al celular.";
            }
            else
            {
                aviso = null;
                _sincronizado = _enLaPc;
                mensaje = Portapapeles.ConTexto(_enLaPc);
            }
        }

        CambiarAviso(aviso);
        return mensaje;
    }

    /// <summary>
    /// Llegó la respuesta del agente al volver a la PC: el texto que hay que escribir en Windows, con saltos de línea
    /// de Windows, o <c>null</c> si no hay que tocar nada (RF-14.2, RF-14.3).
    /// </summary>
    public string? AlRecibir(Portapapeles mensaje)
    {
        ArgumentNullException.ThrowIfNull(mensaje);
        string? escribir = null;
        string? aviso;
        lock (_candado)
        {
            if (!_activo)
            {
                return null;
            }

            aviso = _aviso;
            switch (mensaje.Estado)
            {
                case EstadoPortapapeles.Texto when mensaje.Texto != _sincronizado:
                    _sincronizado = mensaje.Texto;
                    escribir = mensaje.Texto.Replace("\n", "\r\n", StringComparison.Ordinal);
                    aviso = null;
                    break;
                case EstadoPortapapeles.Sensible:
                    aviso = "No traje lo copiado en el celular: Android lo marcó como sensible.";
                    break;
                case EstadoPortapapeles.MuyGrande:
                    aviso = "Lo copiado en el celular es muy grande (más de 256 KB): no lo traje a la PC.";
                    break;
                case EstadoPortapapeles.NoSePudo:
                    aviso = "No pude leer el portapapeles del celular.";
                    break;
            }
        }

        CambiarAviso(aviso);
        return escribir;
    }

    /// <summary>Anota un problema del lado de Windows (por ejemplo, otro programa tenía el portapapeles abierto).</summary>
    public void Avisar(string aviso) => CambiarAviso(aviso);

    private static string AUnix(string texto) =>
        texto.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');

    private void CambiarAviso(string? aviso)
    {
        lock (_candado)
        {
            if (aviso == _aviso)
            {
                return;
            }

            _aviso = aviso;
        }

        AvisoCambiado?.Invoke(aviso);
    }
}
