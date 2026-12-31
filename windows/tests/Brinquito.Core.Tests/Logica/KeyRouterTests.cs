using Brinquito.Core.Logica;
using Brinquito.Core.Modelo;
using Brinquito.Core.Protocolo;

namespace Brinquito.Core.Tests.Logica;

/// <summary>Adónde va cada tecla (T9.2, RF-9, RF-10.5, RF-11, RF-12).</summary>
public class KeyRouterTests
{
    // Teclas virtuales y códigos de exploración de Windows.
    private static readonly KeyStroke A = new(0x41, 0x1E, false, true);
    private static readonly KeyStroke B = new(0x42, 0x30, false, true);
    private static readonly KeyStroke ShiftIzq = new(0xA0, 0x2A, false, true);
    private static readonly KeyStroke CtrlIzq = new(0xA2, 0x1D, false, true);
    private static readonly KeyStroke CtrlDer = new(0xA3, 0x1D, true, true);
    private static readonly KeyStroke AltIzq = new(0xA4, 0x38, false, true);
    private static readonly KeyStroke AltDer = new(0xA5, 0x38, true, true);
    private static readonly KeyStroke CtrlFalsoDeAltGr = new(0xA2, 0x21D, false, true);
    private static readonly KeyStroke Win = new(0x5B, 0x5B, true, true);
    private static readonly KeyStroke Tab = new(0x09, 0x0F, false, true);
    private static readonly KeyStroke F4 = new(0x73, 0x3E, false, true);
    private static readonly KeyStroke SubirVolumen = new(0xAF, 0x30, true, true);
    private static readonly KeyStroke ImprPant = new(0x2C, 0x37, true, true);

    private readonly KeyRouter _router = new();

    private static KeyStroke Sube(KeyStroke t) => t with { Down = false };

    private KeyRouter Capturado()
    {
        _router.Capturar();
        return _router;
    }

    [Fact]
    public void EnLaPcTodoPasaAWindows()
    {
        var d = _router.Procesar(A);

        Assert.Equal(DecisionDeTecla.PasarAWindows, d);
        Assert.False(_router.Capturado);
    }

    [Fact]
    public void EnElDispositivoUnaLetraNoLlegaAWindowsYCambiaElEstado()
    {
        var d = Capturado().Procesar(A);

        Assert.True(d.Consumir);
        Assert.Equal(AccionDeTecla.Teclas, d.Accion);
        Assert.Equal(new Teclas(0, 0x04), d.Teclas);
        Assert.Equal(Teclas.Vacio, _router.Procesar(Sube(A)).Teclas);
    }

    [Fact]
    public void LosModificadoresVanEnBits()
    {
        Capturado().Procesar(ShiftIzq);
        _router.Procesar(AltDer);

        var d = _router.Procesar(A);

        Assert.Equal(new Teclas(0b0100_0010, 0x04), d.Teclas);
    }

    [Fact]
    public void ShiftDerechoConUnNumeroLlevaElShift()
    {
        // El gancho de bajo nivel entrega Shift derecho con la marca de extendida.
        Capturado().Procesar(new KeyStroke(0xA1, 0x36, true, true));

        var d = _router.Procesar(new KeyStroke(0x31, 0x02, false, true));

        Assert.Equal(new Teclas(0b0010_0000, 0x1E), d.Teclas);
    }

    [Fact]
    public void LasRepeticionesDeWindowsNoSeMandan()
    {
        Capturado().Procesar(A);

        var repeticion = _router.Procesar(A);

        Assert.Equal(DecisionDeTecla.Tragar, repeticion);
    }

    [Fact]
    public void ConSieteTeclasSoloEntranLasPrimerasSeis()
    {
        Capturado();
        int[] scans = [0x1E, 0x1F, 0x20, 0x21, 0x22, 0x23, 0x24];
        DecisionDeTecla d = default;
        foreach (var scan in scans)
        {
            d = _router.Procesar(new KeyStroke(0x41, scan, false, true));
        }

        Assert.Equal(new Teclas(0, 0x04, 0x16, 0x07, 0x09, 0x0A, 0x0B), d.Teclas);

        // Al soltar la primera, entra la séptima.
        d = _router.Procesar(new KeyStroke(0x41, 0x1E, false, false));
        Assert.Equal(new Teclas(0, 0x16, 0x07, 0x09, 0x0A, 0x0B, 0x0D), d.Teclas);
    }

    [Fact]
    public void ElCtrlFalsoDeAltGrNoSeMandaYAltGrLlegaComoAltDerecho()
    {
        Capturado();

        Assert.Equal(DecisionDeTecla.Tragar, _router.Procesar(CtrlFalsoDeAltGr));
        var d = _router.Procesar(AltDer);

        Assert.Equal(new Teclas(0b0100_0000), d.Teclas);
        Assert.Equal(AccionDeTecla.Teclas, d.Accion);
    }

    [Fact]
    public void ElCtrlFalsoDeAltGrPasaAWindowsEnLaPc() =>
        Assert.Equal(DecisionDeTecla.PasarAWindows, _router.Procesar(CtrlFalsoDeAltGr));

    [Fact]
    public void CtrlDerechoEsLaTeclaDeRegresoYNoSeMandaAlDispositivo()
    {
        var d = Capturado().Procesar(CtrlDer);

        Assert.Equal(new DecisionDeTecla(true, AccionDeTecla.Regreso), d);
    }

    [Fact]
    public void ElSoltarDeCtrlDerechoYaEnLaPcSeDescarta()
    {
        Capturado().Procesar(CtrlDer);
        _router.Liberar();

        Assert.Equal(DecisionDeTecla.Tragar, _router.Procesar(Sube(CtrlDer)));
        Assert.Equal(DecisionDeTecla.PasarAWindows, _router.Procesar(A));
    }

    [Fact]
    public void CtrlDerechoEnLaPcAvisaElRegresoUnaSolaVezYPasa()
    {
        Assert.Equal(new DecisionDeTecla(false, AccionDeTecla.Regreso), _router.Procesar(CtrlDer));
        Assert.Equal(DecisionDeTecla.PasarAWindows, _router.Procesar(CtrlDer));
        Assert.Equal(DecisionDeTecla.PasarAWindows, _router.Procesar(Sube(CtrlDer)));
    }

    [Fact]
    public void CtrlDerechoRepetidoEnElDispositivoSeDescarta()
    {
        Capturado().Procesar(CtrlDer);

        Assert.Equal(DecisionDeTecla.Tragar, _router.Procesar(CtrlDer));
        Assert.Equal(DecisionDeTecla.Tragar, _router.Procesar(Sube(CtrlDer)));
    }

    [Fact]
    public void WinAltTabYAltF4VanAlDispositivo()
    {
        Capturado();

        Assert.Equal(new Teclas(0b0000_1000), _router.Procesar(Win).Teclas);
        _router.Procesar(Sube(Win));
        _router.Procesar(AltIzq);
        Assert.Equal(new Teclas(0b0000_0100, 0x2B), _router.Procesar(Tab).Teclas);
        _router.Procesar(Sube(Tab));
        Assert.Equal(new Teclas(0b0000_0100, 0x3D), _router.Procesar(F4).Teclas);
    }

    [Fact]
    public void MultimediaEImprPantSeQuedanEnLaPc()
    {
        Capturado();

        Assert.Equal(DecisionDeTecla.PasarAWindows, _router.Procesar(SubirVolumen));
        Assert.Equal(DecisionDeTecla.PasarAWindows, _router.Procesar(Sube(SubirVolumen)));
        Assert.Equal(DecisionDeTecla.PasarAWindows, _router.Procesar(ImprPant));
    }

    [Fact]
    public void UnaTeclaSinCodigoEnElDispositivoNoLlegaANingunLado()
    {
        var d = Capturado().Procesar(new KeyStroke(0xFF, 0x00, false, true));

        Assert.Equal(DecisionDeTecla.Tragar, d);
    }

    [Fact]
    public void SoltarUnaTeclaQueNoEstabaAbajoSeDescarta() =>
        Assert.Equal(DecisionDeTecla.Tragar, Capturado().Procesar(Sube(B)));

    [Fact]
    public void CtrlYAltRealesEnElDispositivoDevuelvenElMouse()
    {
        Capturado().Procesar(CtrlIzq);

        var d = _router.Procesar(AltIzq);

        Assert.Equal(new DecisionDeTecla(true, AccionDeTecla.CtrlAlt), d);
    }

    [Fact]
    public void CtrlYAltEnLaPcTambienAvisanPeroPasan()
    {
        _router.Procesar(CtrlIzq);

        Assert.Equal(new DecisionDeTecla(false, AccionDeTecla.CtrlAlt), _router.Procesar(AltDer));
    }

    [Fact]
    public void AltGrNoCuentaComoCtrlAlt()
    {
        Capturado().Procesar(CtrlFalsoDeAltGr);

        Assert.Equal(AccionDeTecla.Teclas, _router.Procesar(AltDer).Accion);
    }

    [Fact]
    public void UnaTeclaQueBajoEnLaPcSubeEnLaPc()
    {
        _router.Procesar(ShiftIzq);
        _router.Capturar();

        Assert.Equal(DecisionDeTecla.PasarAWindows, _router.Procesar(ShiftIzq)); // repetición
        Assert.Equal(DecisionDeTecla.PasarAWindows, _router.Procesar(Sube(ShiftIzq)));

        // Ya soltada, la siguiente vez va al dispositivo.
        Assert.Equal(AccionDeTecla.Teclas, _router.Procesar(ShiftIzq).Accion);
    }

    [Fact]
    public void UnaTeclaQueBajoEnElDispositivoSubeSinLlegarAWindows()
    {
        Capturado().Procesar(A);
        _router.Liberar();

        Assert.Equal(DecisionDeTecla.Tragar, _router.Procesar(Sube(A)));
        Assert.Equal(DecisionDeTecla.PasarAWindows, _router.Procesar(A));
    }

    [Fact]
    public void SiSeVuelveAPresionarEnLaPcEsDeWindows()
    {
        Capturado().Procesar(A);
        _router.Liberar();

        // Repetición de la misma tecla aún abajo: Windows no la conoce, pero se queda allí desde ahora.
        Assert.Equal(DecisionDeTecla.PasarAWindows, _router.Procesar(A));
        Assert.Equal(DecisionDeTecla.PasarAWindows, _router.Procesar(Sube(A)));
    }

    [Fact]
    public void UnaTeclaPendienteDeTragarSeDescartaSiSeVuelveAlDispositivo()
    {
        Capturado().Procesar(A);
        _router.Liberar();
        _router.Capturar();

        Assert.Equal(DecisionDeTecla.Tragar, _router.Procesar(A));
        Assert.Equal(DecisionDeTecla.Tragar, _router.Procesar(Sube(A)));
    }

    [Fact]
    public void LiberarOlvidaLoQueEstabaAbajo()
    {
        Capturado().Procesar(ShiftIzq);
        _router.Liberar();
        _router.Capturar();

        var d = _router.Procesar(B);

        Assert.Equal(new Teclas(0, 0x05), d.Teclas);
    }
}
