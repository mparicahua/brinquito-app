using Brinquito.Core.Modelo;
using Brinquito.Core.Protocolo;

namespace Brinquito.Core.Tests.Protocolo;

/// <summary>Protocolo de design.md §6 contra los vectores compartidos con el agente (T1.2).</summary>
public class ProtocoloTests
{
    public static TheoryData<string> Nombres => Vectores.Nombres();

    public static TheoryData<string> Invalidos => Vectores.NombresInvalidos();

    [Theory]
    [MemberData(nameof(Nombres))]
    public void EscribeLosBytesExactosDelVector(string nombre)
    {
        var (mensaje, bytes) = Vectores.Vector(nombre);

        Assert.Equal(bytes, ProtocolWriter.Escribir(mensaje));
    }

    [Theory]
    [MemberData(nameof(Nombres))]
    public void LeeElMensajeDelVector(string nombre)
    {
        var (mensaje, bytes) = Vectores.Vector(nombre);
        var lector = new ProtocolReader();

        lector.Agregar(bytes);

        Assert.True(lector.TryLeer(out var leido));
        Assert.Equal(mensaje, leido);
        Assert.False(lector.TryLeer(out _));
    }

    [Theory]
    [MemberData(nameof(Nombres))]
    public void LeeUnMensajePartidoEnTrozosDeUnByte(string nombre)
    {
        var (mensaje, bytes) = Vectores.Vector(nombre);
        var lector = new ProtocolReader();
        Mensaje? leido = null;

        foreach (var b in bytes)
        {
            Assert.Null(leido);
            lector.Agregar([b]);
            lector.TryLeer(out leido);
        }

        Assert.Equal(mensaje, leido);
    }

    [Fact]
    public void LeeVariosMensajesPegados()
    {
        var (mensajes, bytes) = Vectores.Todos();
        var lector = new ProtocolReader();
        var leidos = new List<Mensaje>();

        // Dos veces, en trozos de 7 bytes, para cruzar el tamaño del búfer interno.
        for (var vuelta = 0; vuelta < 2; vuelta++)
        {
            foreach (var trozo in bytes.Chunk(7))
            {
                lector.Agregar(trozo);
                while (lector.TryLeer(out var m))
                {
                    leidos.Add(m);
                }
            }
        }

        Assert.Equal([.. mensajes, .. mensajes], leidos);
    }

    [Fact]
    public void AcumulaMuchosBytesSinLeerlos()
    {
        var lector = new ProtocolReader();
        var mover = ProtocolWriter.Escribir(new Mover(1, 2));

        for (var i = 0; i < 1000; i++)
        {
            lector.Agregar(mover);
        }

        var cuenta = 0;
        while (lector.TryLeer(out var m))
        {
            Assert.Equal(new Mover(1, 2), m);
            cuenta++;
        }

        Assert.Equal(1000, cuenta);
    }

    [Theory]
    [MemberData(nameof(Invalidos))]
    public void UnTipoDesconocidoEsErrorDeProtocolo(string nombre)
    {
        var lector = new ProtocolReader();
        lector.Agregar(Vectores.BytesInvalidos(nombre));

        Assert.Throws<ProtocolException>(() => lector.TryLeer(out _));
    }

    [Fact]
    public void SinBytesNoHayMensaje() => Assert.False(new ProtocolReader().TryLeer(out _));

    [Fact]
    public void LaVersionDelProtocoloEsLaDeLosVectores() =>
        Assert.Equal(ProtocolVersion.Actual, Vectores.VersionProtocolo);

    [Fact]
    public void BotonesUsaLosBitsDelReporteHid()
    {
        var bytes = ProtocolWriter.Escribir(new Botones(MouseButtons.Left | MouseButtons.Middle));

        Assert.Equal([0x11, 0b101], bytes);
    }

    [Fact]
    public void UnTextoDe256KiBCabeYUnoMasLargoNoSeEscribe() // RF-15.3
    {
        var maximo = new string('a', Portapapeles.MaximoBytes);
        var lector = new ProtocolReader();

        lector.Agregar(ProtocolWriter.Escribir(Portapapeles.ConTexto(maximo)));

        Assert.True(lector.TryLeer(out var leido));
        Assert.Equal(Portapapeles.ConTexto(maximo), leido);
        Assert.Throws<ArgumentException>(() => ProtocolWriter.Escribir(Portapapeles.ConTexto(maximo + "b")));
    }

    [Fact]
    public void ElLargoDelPortapapelesCuentaBytesUtf8() =>
        Assert.Equal([0x30, 0, 2, 0, 0, 0, 0xC3, 0xB1], ProtocolWriter.Escribir(Portapapeles.ConTexto("ñ")));

    [Fact]
    public void EsperaElTextoCompletoAntesDeEntregarElPortapapeles()
    {
        var bytes = ProtocolWriter.Escribir(Portapapeles.ConTexto("Hola"));
        var lector = new ProtocolReader();

        lector.Agregar(bytes.AsSpan(0, bytes.Length - 1));
        Assert.False(lector.TryLeer(out _));
        lector.Agregar(bytes.AsSpan(bytes.Length - 1));

        Assert.True(lector.TryLeer(out var leido));
        Assert.Equal(Portapapeles.ConTexto("Hola"), leido);
    }

    [Fact]
    public void UnPortapapelesSinTextoLlevaElMotivo() =>
        Assert.Equal(new Portapapeles(EstadoPortapapeles.Sensible, string.Empty), Portapapeles.Sin(EstadoPortapapeles.Sensible));

    [Fact]
    public void LaExcepcionDeProtocoloTieneLosConstructoresDeSiempre()
    {
        Assert.NotNull(new ProtocolException());
        Assert.Equal("x", new ProtocolException("x", new InvalidOperationException()).Message);
    }
}
