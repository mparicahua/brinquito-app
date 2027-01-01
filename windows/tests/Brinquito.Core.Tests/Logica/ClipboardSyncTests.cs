using Brinquito.Core.Logica;
using Brinquito.Core.Protocolo;

namespace Brinquito.Core.Tests.Logica;

/// <summary>Cuándo se manda y cuándo se escribe el portapapeles, con la opción A de RF-14 (T13.1).</summary>
public class ClipboardSyncTests
{
    private readonly ClipboardSync _s = new();

    [Fact]
    public void SinNadaCopiadoNoSeMandaNada() => Assert.Null(_s.AlSaltar());

    [Fact]
    public void LoCopiadoEnLaPcSeMandaAlSaltar() // RF-14.1
    {
        _s.CopiadoEnLaPc("Hola", privado: false);

        Assert.Equal(Portapapeles.ConTexto("Hola"), _s.AlSaltar());
    }

    [Fact]
    public void SiNoCambioNoSeVuelveAMandar() // RF-14.3
    {
        _s.CopiadoEnLaPc("Hola", privado: false);
        _s.AlSaltar();

        Assert.Null(_s.AlSaltar());
        _s.CopiadoEnLaPc("Hola", privado: false);
        Assert.Null(_s.AlSaltar());
    }

    [Fact]
    public void LosSaltosDeLineaDeWindowsViajanComoBarraN() // RF-15.4
    {
        _s.CopiadoEnLaPc("a\r\nb", privado: false);

        Assert.Equal(Portapapeles.ConTexto("a\nb"), _s.AlSaltar());
    }

    [Fact]
    public void LoPrivadoNoSeMandaYSeDice() // RF-16.1
    {
        _s.CopiadoEnLaPc("clave", privado: true);

        Assert.Null(_s.AlSaltar());
        Assert.Contains("privado", _s.Aviso, StringComparison.Ordinal);
    }

    [Fact]
    public void MasDe256KiBNoSeMandaYSeDice() // RF-15.3
    {
        _s.CopiadoEnLaPc(new string('ñ', (Portapapeles.MaximoBytes / 2) + 1), privado: false);

        Assert.Null(_s.AlSaltar());
        Assert.Contains("grande", _s.Aviso, StringComparison.Ordinal);
    }

    [Fact]
    public void LoQueLlegaDelCelularSeEscribeConSaltosDeWindows() // RF-14.2, RF-15.4
    {
        Assert.Equal("uno\r\ndos", _s.AlRecibir(Portapapeles.ConTexto("uno\ndos")));
    }

    [Fact]
    public void LoQueLlegoDelCelularNoSeVuelveAMandar()
    {
        var texto = _s.AlRecibir(Portapapeles.ConTexto("del celular"))!;

        // Windows avisa que cambió su portapapeles porque Brinquito lo escribió.
        _s.CopiadoEnLaPc(texto, privado: false);

        Assert.Null(_s.AlSaltar());
    }

    [Fact]
    public void LoMismoQueSeMandoNoSeEscribeOtraVez()
    {
        _s.CopiadoEnLaPc("igual", privado: false);
        _s.AlSaltar();

        Assert.Null(_s.AlRecibir(Portapapeles.ConTexto("igual")));
    }

    [Fact]
    public void DespuesDeRecibirAlgoUnaCopiaNuevaEnLaPcSeManda()
    {
        _s.CopiadoEnLaPc("A", privado: false);
        _s.AlSaltar();
        _s.AlRecibir(Portapapeles.ConTexto("B"));

        _s.CopiadoEnLaPc("A", privado: false);

        Assert.Equal(Portapapeles.ConTexto("A"), _s.AlSaltar());
    }

    [Theory]
    [InlineData(EstadoPortapapeles.SinCambios, null)]
    [InlineData(EstadoPortapapeles.SinTexto, null)]
    [InlineData(EstadoPortapapeles.Sensible, "sensible")]
    [InlineData(EstadoPortapapeles.MuyGrande, "grande")]
    [InlineData(EstadoPortapapeles.NoSePudo, "leer")]
    public void UnPortapapelesSinTextoNoTocaWindows(EstadoPortapapeles estado, string? aviso)
    {
        Assert.Null(_s.AlRecibir(Portapapeles.Sin(estado)));

        if (aviso is null)
        {
            Assert.Null(_s.Aviso);
        }
        else
        {
            Assert.Contains(aviso, _s.Aviso, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void ApagadoNoMandaNiEscribe() // RF-16.4
    {
        _s.Activo = false;
        _s.CopiadoEnLaPc("Hola", privado: false);

        Assert.Null(_s.AlSaltar());
        Assert.Null(_s.AlRecibir(Portapapeles.ConTexto("x")));
    }

    [Fact]
    public void UnEnvioBienHechoBorraElAvisoViejo()
    {
        _s.CopiadoEnLaPc("clave", privado: true);
        _s.AlSaltar();

        _s.CopiadoEnLaPc("normal", privado: false);
        _s.AlSaltar();

        Assert.Null(_s.Aviso);
    }

    [Fact]
    public void ElAvisoCambiadoSeAnuncia()
    {
        var avisos = new List<string?>();
        _s.AvisoCambiado += avisos.Add;

        _s.CopiadoEnLaPc("clave", privado: true);
        _s.AlSaltar();
        _s.AlSaltar();

        Assert.Single(avisos);
    }

    [Fact]
    public void UnTextoNuloDeWindowsEsComoNoHaberCopiadoTexto()
    {
        _s.CopiadoEnLaPc("Hola", privado: false);
        _s.CopiadoEnLaPc(null, privado: false);

        Assert.Null(_s.AlSaltar());
    }
}
