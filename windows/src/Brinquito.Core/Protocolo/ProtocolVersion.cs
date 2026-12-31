namespace Brinquito.Core.Protocolo;

/// <summary>
/// Versión del protocolo. Es la misma que <c>Contrato.VERSION_PROTOCOLO</c> del agente y la de
/// <c>protocolo/vectores.json</c>; cambia cuando cambia algún mensaje.
/// </summary>
public static class ProtocolVersion
{
    public const ushort Actual = 1;
}
