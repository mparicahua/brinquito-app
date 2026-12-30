using Brinquito.Core.Protocolo;

namespace Brinquito.Core.Puertos;

/// <summary>
/// Cómo el controlador le manda mensajes al agente. Lo implementa <c>AgentSession</c>; en las pruebas, un doble.
/// </summary>
public interface IAgentLink
{
    /// <summary>Pone el mensaje en la cola de envío. No bloquea ni lanza excepciones (arquitectura.md §5).</summary>
    void Enviar(Mensaje mensaje);
}
