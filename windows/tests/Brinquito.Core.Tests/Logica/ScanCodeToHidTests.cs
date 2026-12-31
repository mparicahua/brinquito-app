using Brinquito.Core.Logica;

namespace Brinquito.Core.Tests.Logica;

/// <summary>Tabla de posiciones de Windows a códigos HID (T9.1, RF-10.1, RF-11.1).</summary>
public class ScanCodeToHidTests
{
    [Theory]
    [InlineData(0x1E, 0x04)] // A
    [InlineData(0x2C, 0x1D)] // Z
    [InlineData(0x10, 0x14)] // Q
    [InlineData(0x32, 0x10)] // M
    [InlineData(0x02, 0x1E)] // 1
    [InlineData(0x0B, 0x27)] // 0
    [InlineData(0x39, 0x2C)] // Espacio
    [InlineData(0x1C, 0x28)] // Enter
    [InlineData(0x0E, 0x2A)] // Retroceso
    [InlineData(0x0F, 0x2B)] // Tab
    [InlineData(0x01, 0x29)] // Esc
    [InlineData(0x3A, 0x39)] // Bloq Mayús
    public void TeclasComunes(int scan, int hid) => Assert.Equal(hid, ScanCodeToHid.Buscar(scan, extendida: false));

    [Theory]
    [InlineData(0x27, 0x33)] // ñ
    [InlineData(0x1A, 0x2F)] // tilde ´ en Latinoamérica
    [InlineData(0x28, 0x34)] // { [ en Latinoamérica
    [InlineData(0x29, 0x35)] // | ° en Latinoamérica
    [InlineData(0x0C, 0x2D)] // ' ?
    [InlineData(0x0D, 0x2E)] // ¿ ¡
    [InlineData(0x56, 0x64)] // < > de los teclados ISO
    [InlineData(0x2B, 0x31)] // } ] junto a Enter
    [InlineData(0x35, 0x38)] // - _
    public void TeclasDeUnTecladoEnEspanol(int scan, int hid) => Assert.Equal(hid, ScanCodeToHid.Buscar(scan, extendida: false));

    [Theory]
    [InlineData(0x48, 0x52)] // Arriba
    [InlineData(0x50, 0x51)] // Abajo
    [InlineData(0x4B, 0x50)] // Izquierda
    [InlineData(0x4D, 0x4F)] // Derecha
    [InlineData(0x53, 0x4C)] // Supr
    [InlineData(0x47, 0x4A)] // Inicio
    [InlineData(0x4F, 0x4D)] // Fin
    [InlineData(0x1D, 0xE4)] // Ctrl derecho
    [InlineData(0x38, 0xE6)] // Alt derecho (AltGr)
    [InlineData(0x5B, 0xE3)] // Win izquierdo
    [InlineData(0x1C, 0x58)] // Enter del numérico
    [InlineData(0x45, 0x53)] // Bloq Num
    [InlineData(0x36, 0xE5)] // Shift derecho, como lo entrega el gancho de bajo nivel
    public void TeclasExtendidas(int scan, int hid) => Assert.Equal(hid, ScanCodeToHid.Buscar(scan, extendida: true));

    [Theory]
    [InlineData(0x47, 0x5F)] // 7 del numérico (la misma posición que Inicio, sin E0)
    [InlineData(0x52, 0x62)] // 0 del numérico
    [InlineData(0x53, 0x63)] // . del numérico
    [InlineData(0x4E, 0x57)] // + del numérico
    [InlineData(0x37, 0x55)] // * del numérico
    [InlineData(0x45, 0x48)] // Pausa
    public void TecladoNumericoYPausa(int scan, int hid) => Assert.Equal(hid, ScanCodeToHid.Buscar(scan, extendida: false));

    [Fact]
    public void FuncionesDeF1aF12()
    {
        Assert.Equal(0x3A, ScanCodeToHid.Buscar(0x3B, false));
        Assert.Equal(0x43, ScanCodeToHid.Buscar(0x44, false));
        Assert.Equal(0x44, ScanCodeToHid.Buscar(0x57, false));
        Assert.Equal(0x45, ScanCodeToHid.Buscar(0x58, false));
    }

    [Theory]
    [InlineData(0x00, false)]
    [InlineData(0x7F, false)]
    [InlineData(0x2A, true)] // Shift falso que Windows agrega con algunas teclas extendidas
    [InlineData(0xFF, false)]
    public void SinCodigoConocidoDaCero(int scan, bool extendida) => Assert.Equal(0, ScanCodeToHid.Buscar(scan, extendida));

    [Fact]
    public void SoloCuentaElByteBajo() => Assert.Equal(0xE0, ScanCodeToHid.Buscar(0x21D, false));

    [Fact]
    public void LosModificadoresVanDe0xE0a0xE7()
    {
        Assert.True(ScanCodeToHid.EsModificador(0xE0));
        Assert.True(ScanCodeToHid.EsModificador(0xE7));
        Assert.False(ScanCodeToHid.EsModificador(0x04));
    }
}
