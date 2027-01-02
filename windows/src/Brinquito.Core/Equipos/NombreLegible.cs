namespace Brinquito.Core.Equipos;

/// <summary>Elige el nombre que ve el usuario para un equipo (RF-E1.2, specs/hito-equipos.md §2.4).</summary>
public static class NombreLegible
{
    /// <summary>
    /// El primero que tenga texto: el nombre del equipo en sus ajustes (<c>settings get global device_name</c>), el
    /// nombre comercial (<c>ro.product.marketname</c>) o el modelo (<c>ro.product.model</c>, con espacios en vez de
    /// guiones bajos). <c>settings</c> responde <c>null</c> cuando no hay nombre.
    /// </summary>
    public static string Elegir(string? nombreEnAjustes, string? nombreComercial, string modelo)
    {
        ArgumentNullException.ThrowIfNull(modelo);
        return Limpio(nombreEnAjustes) ?? Limpio(nombreComercial) ?? modelo.Trim().Replace('_', ' ');
    }

    private static string? Limpio(string? texto)
    {
        var t = texto?.Trim();
        return string.IsNullOrEmpty(t) || t == "null" ? null : t;
    }
}
