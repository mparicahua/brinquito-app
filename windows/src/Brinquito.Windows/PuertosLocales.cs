using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Brinquito.Core.Puertos;

namespace Brinquito.Windows;

/// <summary>
/// <see cref="ILocalPorts"/> con la tabla de puertos que escuchan en la PC (RF-E4.7). <c>adb reverse</c> llega a la
/// PC por <c>127.0.0.1</c>, así que un servidor que escucha solo en <c>::1</c> puede no verse (riesgo R-E2).
/// </summary>
public sealed class PuertosLocales : ILocalPorts
{
    public EscuchaEnPc Escucha(int puerto)
    {
        IPEndPoint[] activos;
        try
        {
            activos = IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners();
        }
        catch (NetworkInformationException)
        {
            return EscuchaEnPc.Si; // sin la tabla no se avisa nada
        }

        var enPuerto = activos.Where(e => e.Port == puerto).ToList();
        if (enPuerto.Count == 0)
        {
            return EscuchaEnPc.Nada;
        }

        var soloIpv6Local = enPuerto.All(e => e.AddressFamily == AddressFamily.InterNetworkV6 && IPAddress.IsLoopback(e.Address));
        return soloIpv6Local ? EscuchaEnPc.SoloIpv6 : EscuchaEnPc.Si;
    }
}
