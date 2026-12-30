using Brinquito.Core.Protocolo;

namespace Brinquito.Core.Sesion;

/// <summary>El agente no aceptó la conexión o no respondió el saludo.</summary>
public sealed class AgentException : Exception
{
    public AgentException()
    {
    }

    public AgentException(string message)
        : base(message)
    {
    }

    public AgentException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public AgentException(CodigoError codigo)
        : base(Describir(codigo)) => Codigo = codigo;

    /// <summary>Código que mandó el agente, si lo mandó.</summary>
    public CodigoError? Codigo { get; }

    /// <summary>Explicación en una frase de cada código de error (RF-8.3).</summary>
    public static string Describir(CodigoError codigo) => codigo switch
    {
        CodigoError.VersionDistinta => "El agente del celular es de otra versión; vuelve a conectar el celular para copiar el correcto.",
        CodigoError.SinMouseVirtual => "Android no dejó crear el mouse virtual. En Xiaomi o POCO, activa \"Depuración USB (ajustes de seguridad)\" y reinicia el celular.",
        CodigoError.SinSaludo => "El agente recibió datos antes del saludo.",
        CodigoError.MensajeDesconocido => "El agente recibió un mensaje que no entiende.",
        _ => $"El agente respondió con el error {(byte)codigo}.",
    };
}
