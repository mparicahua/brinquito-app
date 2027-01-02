using Brinquito.Core.Archivos;

namespace Brinquito.Core.Tests.Archivos;

/// <summary>TA1.1: carpetas, nombres repetidos y nombres temporales (RF-A3).</summary>
public class PlanDeCopiaTests
{
    private const string Carpeta = PlanDeCopia.CarpetaPorDefecto;
    private static readonly DateTimeOffset Fecha = new(2026, 8, 16, 21, 8, 43, TimeSpan.FromHours(-5));

    private static ElementoLocal Archivo(string relativa, long tamano = 10) => new(@"C:\x\" + relativa, relativa, tamano, Fecha);

    [Fact]
    public void UnArchivoSueltoVaALaCarpetaDeDescargasConNombreTemporalOculto() // RF-A3.1, RF-A3.6
    {
        var plan = PlanDeCopia.Armar([Archivo("foto.jpg", 369_199)], []);

        Assert.Equal([Carpeta], plan.Carpetas);
        var copia = Assert.Single(plan.Archivos);
        Assert.Equal(Carpeta + "/foto.jpg", copia.Destino);
        Assert.Equal(Carpeta + "/.foto.jpg.brinquito", copia.Temporal);
        Assert.Equal("foto.jpg", copia.Nombre);
        Assert.Equal(Fecha, copia.Modificado); // RF-A3.3
        Assert.Equal(369_199, plan.TotalBytes);
    }

    [Fact]
    public void LaCarpetaDePrincipioEsDescargasBrinquitoEnElAlmacenamientoInterno()
    {
        Assert.Equal("/storage/emulated/0/Download/Brinquito", PlanDeCopia.CarpetaPorDefecto);
        Assert.Equal("Descargas/Brinquito", PlanDeCopia.CarpetaParaElUsuario);
    }

    [Theory] // RF-A3.4, pregunta 2
    [InlineData("foto.jpg", new[] { "foto.jpg" }, "foto (1).jpg")]
    [InlineData("foto.jpg", new[] { "foto.jpg", "foto (1).jpg" }, "foto (2).jpg")]
    [InlineData("Foto.JPG", new[] { "foto.jpg" }, "Foto (1).JPG")]
    [InlineData("LEEME", new[] { "LEEME" }, "LEEME (1)")]
    [InlineData(".bashrc", new[] { ".bashrc" }, ".bashrc (1)")]
    [InlineData("datos.tar.gz", new[] { "datos.tar.gz" }, "datos.tar (1).gz")]
    public void UnNombreRepetidoSeGuardaConNumero(string nombre, string[] existentes, string esperado)
    {
        var plan = PlanDeCopia.Armar([Archivo(nombre)], existentes);

        Assert.Equal(Carpeta + "/" + esperado, Assert.Single(plan.Archivos).Destino);
    }

    [Fact]
    public void DosArchivosConElMismoNombreEnElMismoEnvioNoSePisan()
    {
        var plan = PlanDeCopia.Armar([new ElementoLocal(@"C:\a\foto.jpg", "foto.jpg", 1, Fecha), new ElementoLocal(@"C:\b\foto.jpg", "foto.jpg", 1, Fecha)], []);

        Assert.Equal(["foto.jpg", "foto (1).jpg"], plan.Archivos.Select(a => a.Nombre));
    }

    [Fact]
    public void UnaCarpetaLlegaConSusSubcarpetasYLasVaciasTambien() // RF-A3.5, pregunta 3
    {
        var plan = PlanDeCopia.Armar(
            [
                new ElementoLocal(@"C:\x\Clases", "Clases", 0, Fecha, EsCarpeta: true),
                Archivo("Clases/Semana 1/apuntes.pdf", 100),
                Archivo("Clases/Semana 1/tarea.docx", 50),
                new ElementoLocal(@"C:\x\Clases\Vacía", "Clases/Vacía", 0, Fecha, EsCarpeta: true),
            ],
            []);

        Assert.Equal([Carpeta, Carpeta + "/Clases", Carpeta + "/Clases/Semana 1", Carpeta + "/Clases/Vacía"], plan.Carpetas);
        Assert.Equal([Carpeta + "/Clases/Semana 1/apuntes.pdf", Carpeta + "/Clases/Semana 1/tarea.docx"], plan.Archivos.Select(a => a.Destino));
        Assert.Equal(Carpeta + "/Clases/Semana 1/.apuntes.pdf.brinquito", plan.Archivos[0].Temporal);
        Assert.Equal(150, plan.TotalBytes);
    }

    [Fact]
    public void UnaCarpetaRepetidaSeRenombraYSuContenidoVaALaNueva()
    {
        var plan = PlanDeCopia.Armar([Archivo("Clases/a.pdf"), Archivo("Clases/b.pdf")], ["Clases"]);

        Assert.Equal([Carpeta + "/Clases (1)/a.pdf", Carpeta + "/Clases (1)/b.pdf"], plan.Archivos.Select(a => a.Destino));
        Assert.Contains(Carpeta + "/Clases (1)", plan.Carpetas);
    }

    [Fact]
    public void UnaCarpetaConPuntoNoSeConfundeConExtension()
    {
        var plan = PlanDeCopia.Armar([Archivo("v1.2/a.txt")], ["v1.2"]);

        Assert.Equal(Carpeta + "/v1.2 (1)/a.txt", Assert.Single(plan.Archivos).Destino);
    }

    [Fact]
    public void NombresConEspaciosEnesYEmojisSeConservan()
    {
        var plan = PlanDeCopia.Armar([Archivo("año 2026 🎉 l'examen.pdf")], []);

        Assert.Equal(Carpeta + "/año 2026 🎉 l'examen.pdf", Assert.Single(plan.Archivos).Destino);
    }

    [Fact]
    public void LasBarrasInvertidasYLosPuntosDeRutaNoSalenDeLaCarpeta()
    {
        var plan = PlanDeCopia.Armar([Archivo(@"..\Clases\..\a.txt")], []);

        Assert.StartsWith(Carpeta + "/", Assert.Single(plan.Archivos).Destino, StringComparison.Ordinal);
        Assert.Equal(Carpeta + "/Clases/a.txt", plan.Archivos[0].Destino);
    }

    [Fact]
    public void ArchivosDeMasDe4GBSeSumanSinDesbordar() // RF-A5.1
    {
        var plan = PlanDeCopia.Armar([Archivo("video.mp4", 5L * 1024 * 1024 * 1024), Archivo("otro.mp4", 3L * 1024 * 1024 * 1024)], []);

        Assert.Equal(8L * 1024 * 1024 * 1024, plan.TotalBytes);
    }

    [Theory]
    [InlineData(".foto.jpg.brinquito", true)]
    [InlineData("foto.jpg.brinquito", false)]
    [InlineData(".brinquito", false)]
    [InlineData("foto.jpg", false)]
    public void ReconoceLosTemporalesQueQuedaronDeAntes(string nombre, bool esTemporal)
    {
        Assert.Equal(esTemporal, PlanDeCopia.EsTemporal(nombre));
    }

    [Fact]
    public void LaCarpetaDeDestinoSePuedeCambiarYSinBarraFinal()
    {
        var plan = PlanDeCopia.Armar([Archivo("a.txt")], [], "/storage/emulated/0/Pictures/Brinquito/");

        Assert.Equal("/storage/emulated/0/Pictures/Brinquito/a.txt", Assert.Single(plan.Archivos).Destino);
    }
}
