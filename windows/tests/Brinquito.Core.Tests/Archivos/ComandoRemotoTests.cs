using Brinquito.Core.Archivos;

namespace Brinquito.Core.Tests.Archivos;

/// <summary>TA1.1: comandos de shell con nombres raros y lectura de su salida (RNF-A5).</summary>
public class ComandoRemotoTests
{
    [Theory]
    [InlineData("foto.jpg", "'foto.jpg'")]
    [InlineData("mi foto.jpg", "'mi foto.jpg'")]
    [InlineData("l'año.pdf", @"'l'\''año.pdf'")]
    [InlineData("$(rm -rf /).txt", "'$(rm -rf /).txt'")]
    [InlineData("a`b`;c.txt", "'a`b`;c.txt'")]
    [InlineData("🎉 \"hola\".png", "'🎉 \"hola\".png'")]
    public void CitaCualquierNombreEntreComillasSimples(string nombre, string esperado)
    {
        Assert.Equal(esperado, ComandoRemoto.Citar(nombre));
    }

    [Fact]
    public void NoAceptaElCaracterNulo()
    {
        Assert.Throws<ArgumentException>(() => ComandoRemoto.Citar("a\0b"));
    }

    [Fact]
    public void ArmaLosComandos()
    {
        const string ruta = "/storage/emulated/0/Download/Brinquito/mi foto.jpg";
        Assert.Equal("mkdir -p '/storage/emulated/0/Download/Brinquito'", ComandoRemoto.CrearCarpeta("/storage/emulated/0/Download/Brinquito"));
        Assert.Equal("ls -1a '/x y' 2>/dev/null", ComandoRemoto.Listar("/x y"));
        Assert.Equal("df -k '/x' 2>/dev/null", ComandoRemoto.EspacioLibre("/x"));
        Assert.Equal("mv '/x/.a.brinquito' '/x/a'", ComandoRemoto.Renombrar("/x/.a.brinquito", "/x/a"));
        Assert.Equal("rm -f '/x/.a.brinquito'", ComandoRemoto.Borrar("/x/.a.brinquito"));
        Assert.Equal($"content call --uri content://media --method scan_file --arg '{ruta}'", ComandoRemoto.Registrar(ruta)); // PA0.2b
    }

    [Fact]
    public void LeeLosNombresSinPuntoNiPuntoPuntoYConFinesDeLineaDeWindows()
    {
        var nombres = ComandoRemoto.LeerNombres(".\r\n..\r\nfoto.jpg\r\nmi carpeta\r\n.foto2.jpg.brinquito\r\n\r\n");

        Assert.Equal(["foto.jpg", "mi carpeta", ".foto2.jpg.brinquito"], nombres);
    }

    [Fact]
    public void LeeElEspacioLibreDeDf()
    {
        const string salida = "Filesystem     1K-blocks     Used Available Use% Mounted on\n/dev/fuse      229453460 54012344 175441116  24% /storage/emulated\n";

        Assert.Equal(175_441_116L * 1024, ComandoRemoto.LeerEspacioLibre(salida));
    }

    [Theory]
    [InlineData("")]
    [InlineData("df: /x: No such file or directory")]
    [InlineData("Filesystem 1K-blocks Used Available\n/dev/fuse 1 2")]
    [InlineData("Filesystem 1K-blocks Used Available\n/dev/fuse 1 2 muchos")]
    public void SiNoEntiendeDfDevuelveNulo(string salida)
    {
        Assert.Null(ComandoRemoto.LeerEspacioLibre(salida));
    }
}
