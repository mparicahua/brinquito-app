namespace Brinquito.Core.Puertos;

/// <summary>Si algo escucha en un puerto de la PC (RF-E4.7).</summary>
public enum EscuchaEnPc
{
    /// <summary>Nada escucha: la página no va a cargar en el equipo.</summary>
    Nada = 0,

    /// <summary>Escucha solo en IPv6 (<c>::1</c>); puede no verse desde el equipo (riesgo R-E2).</summary>
    SoloIpv6 = 1,

    /// <summary>Escucha en IPv4 (<c>127.0.0.1</c> o todas las direcciones).</summary>
    Si = 2,
}

/// <summary>Pregunta a la PC qué puertos escuchan. Lo implementa la parte de Windows.</summary>
public interface ILocalPorts
{
    EscuchaEnPc Escucha(int puerto);
}
