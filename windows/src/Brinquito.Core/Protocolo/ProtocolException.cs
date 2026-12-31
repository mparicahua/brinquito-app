namespace Brinquito.Core.Protocolo;

/// <summary>Los bytes recibidos no siguen el protocolo (design.md §6): se cierra el canal.</summary>
public sealed class ProtocolException : Exception
{
    public ProtocolException()
    {
    }

    public ProtocolException(string message)
        : base(message)
    {
    }

    public ProtocolException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
