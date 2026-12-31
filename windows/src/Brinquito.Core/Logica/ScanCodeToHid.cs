namespace Brinquito.Core.Logica;

/// <summary>
/// Posición de una tecla en Windows (código de exploración del conjunto 1 y si es extendida) → código HID de la
/// página 0x07 (design.md §11.2, ADR 0011). Se manda la posición y no la letra: la distribución la aplica Android.
/// </summary>
public static class ScanCodeToHid
{
    /// <summary>Primer modificador HID (<c>Ctrl</c> izquierdo); los 8 modificadores van de 0xE0 a 0xE7.</summary>
    public const byte PrimerModificador = 0xE0;

    private static readonly byte[] Normales = CrearNormales();
    private static readonly byte[] Extendidas = CrearExtendidas();

    /// <summary>El código HID, o 0 si la tecla no tiene uno conocido.</summary>
    /// <param name="scanCode">Código de exploración; solo cuenta el byte bajo.</param>
    /// <param name="extendida">La tecla viene con el prefijo E0.</param>
    public static byte Buscar(int scanCode, bool extendida)
    {
        var codigo = scanCode & 0xFF;
        if (codigo >= 0x80)
        {
            return 0;
        }

        return extendida ? Extendidas[codigo] : Normales[codigo];
    }

    /// <summary><c>true</c> para los 8 modificadores (<c>Ctrl</c>, <c>Shift</c>, <c>Alt</c> y <c>Win</c>, izquierdos y derechos).</summary>
    public static bool EsModificador(byte hid) => hid >= PrimerModificador && hid <= 0xE7;

    private static byte[] CrearNormales()
    {
        var t = new byte[0x80];
        t[0x01] = 0x29; // Esc

        // Fila de números: 1 … 9, 0.
        for (var i = 0; i < 10; i++)
        {
            t[0x02 + i] = (byte)(0x1E + i);
        }

        t[0x0C] = 0x2D; // - (en español: ')
        t[0x0D] = 0x2E; // = (en español: ¿ o ¡)
        t[0x0E] = 0x2A; // Retroceso
        t[0x0F] = 0x2B; // Tab
        byte[] q = [0x14, 0x1A, 0x08, 0x15, 0x17, 0x1C, 0x18, 0x0C, 0x12, 0x13]; // Q W E R T Y U I O P
        q.CopyTo(t, 0x10);
        t[0x1A] = 0x2F; // [ (en Latinoamérica: tilde ´)
        t[0x1B] = 0x30; // ] (en Latinoamérica: + *)
        t[0x1C] = 0x28; // Enter
        t[0x1D] = 0xE0; // Ctrl izquierdo
        byte[] a = [0x04, 0x16, 0x07, 0x09, 0x0A, 0x0B, 0x0D, 0x0E, 0x0F]; // A S D F G H J K L
        a.CopyTo(t, 0x1E);
        t[0x27] = 0x33; // ; (en español: ñ)
        t[0x28] = 0x34; // ' (en Latinoamérica: { [)
        t[0x29] = 0x35; // ` (en Latinoamérica: | °)
        t[0x2A] = 0xE1; // Shift izquierdo
        t[0x2B] = 0x31; // \ (en ISO, la tecla junto a Enter; Linux la trata igual que 0x32)
        byte[] z = [0x1D, 0x1B, 0x06, 0x19, 0x05, 0x11, 0x10]; // Z X C V B N M
        z.CopyTo(t, 0x2C);
        t[0x33] = 0x36; // ,
        t[0x34] = 0x37; // .
        t[0x35] = 0x38; // / (en español: - _)
        t[0x36] = 0xE5; // Shift derecho
        t[0x37] = 0x55; // * del teclado numérico
        t[0x38] = 0xE2; // Alt izquierdo
        t[0x39] = 0x2C; // Espacio
        t[0x3A] = 0x39; // Bloq Mayús

        // F1 … F10.
        for (var i = 0; i < 10; i++)
        {
            t[0x3B + i] = (byte)(0x3A + i);
        }

        t[0x45] = 0x48; // Pausa (en el gancho llega como 0x45 sin E0; Bloq Num es 0x45 con E0)
        t[0x46] = 0x47; // Bloq Despl
        byte[] numerico = [0x5F, 0x60, 0x61, 0x56, 0x5C, 0x5D, 0x5E, 0x57, 0x59, 0x5A, 0x5B, 0x62, 0x63]; // 7 8 9 - 4 5 6 + 1 2 3 0 .
        numerico.CopyTo(t, 0x47);
        t[0x56] = 0x64; // < > de los teclados ISO (español)
        t[0x57] = 0x44; // F11
        t[0x58] = 0x45; // F12

        // F13 … F23 y F24.
        for (var i = 0; i < 11; i++)
        {
            t[0x64 + i] = (byte)(0x68 + i);
        }

        t[0x76] = 0x73;
        return t;
    }

    private static byte[] CrearExtendidas()
    {
        var t = new byte[0x80];
        t[0x1C] = 0x58; // Enter del teclado numérico
        t[0x1D] = 0xE4; // Ctrl derecho
        t[0x35] = 0x54; // / del teclado numérico
        t[0x36] = 0xE5; // Shift derecho: el gancho de bajo nivel de Windows lo marca como extendido
        t[0x37] = 0x46; // Impr Pant
        t[0x38] = 0xE6; // Alt derecho (AltGr)
        t[0x45] = 0x53; // Bloq Num
        t[0x47] = 0x4A; // Inicio
        t[0x48] = 0x52; // Flecha arriba
        t[0x49] = 0x4B; // RePág
        t[0x4B] = 0x50; // Flecha izquierda
        t[0x4D] = 0x4F; // Flecha derecha
        t[0x4F] = 0x4D; // Fin
        t[0x50] = 0x51; // Flecha abajo
        t[0x51] = 0x4E; // AvPág
        t[0x52] = 0x49; // Insert
        t[0x53] = 0x4C; // Supr
        t[0x5B] = 0xE3; // Win izquierdo
        t[0x5C] = 0xE7; // Win derecho
        t[0x5D] = 0x65; // Menú contextual
        return t;
    }
}
