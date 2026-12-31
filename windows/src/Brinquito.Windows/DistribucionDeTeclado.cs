namespace Brinquito.Windows;

/// <summary>
/// Nombre de la distribución de teclado que usa Windows, para decirle al usuario cuál elegir en el celular
/// (RF-10.3). Solo se traducen las más comunes; las demás se muestran con su código.
/// </summary>
public static unsafe class DistribucionDeTeclado
{
    private static readonly Dictionary<string, string> Nombres = new(StringComparer.OrdinalIgnoreCase)
    {
        ["0000080A"] = "Español (Latinoamérica)",
        ["0000040A"] = "Español (España)",
        ["0001040A"] = "Español (España)",
        ["00000409"] = "Inglés (EE. UU.)",
        ["00020409"] = "Inglés (EE. UU., internacional)",
        ["00000809"] = "Inglés (Reino Unido)",
        ["00000416"] = "Portugués (Brasil)",
        ["0000040C"] = "Francés",
        ["00000407"] = "Alemán",
    };

    /// <summary>El nombre de la distribución activa, o su código si no es una de las conocidas.</summary>
    public static string Actual()
    {
        var buffer = stackalloc char[9];
        if (!Win32.GetKeyboardLayoutName(buffer))
        {
            return "desconocida";
        }

        return Nombre(new string(buffer));
    }

    /// <summary>Nombre de una distribución por su código de Windows (KLID).</summary>
    public static string Nombre(string klid) =>
        Nombres.TryGetValue(klid, out var nombre) ? nombre : $"código {klid}";
}
