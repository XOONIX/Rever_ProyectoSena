using Extensions;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using System.IO;
using System.Text;
using Xunit;

namespace rever.Tests.Extensions
{
    public class ArchivoValidadorTest
    {
        private const long MaxImagen = 10 * 1024 * 1024;
        private const long MaxDocumento = 15 * 1024 * 1024;

        private static readonly byte[] BytesJpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10];
        private static readonly byte[] BytesPng = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
        private static readonly byte[] BytesWebp = [0x52, 0x49, 0x46, 0x46, 0x24, 0x00, 0x00, 0x00, 0x57, 0x45, 0x42, 0x50];
        private static readonly byte[] BytesPdf = Encoding.UTF8.GetBytes("%PDF-1.4\n1 0 obj\n");
        private static readonly byte[] BytesGif = Encoding.ASCII.GetBytes("GIF89a\x01\x00\x01\x00");
        private static readonly byte[] BytesBmp = [0x42, 0x4D, 0x1E, 0x00, 0x00, 0x00];

        private static IFormFile CrearArchivo(byte[] bytes, string nombre, string? contentType)
        {
            var ms = new MemoryStream(bytes);
            return new FormFile(ms, 0, bytes.Length, "archivo", nombre)
            {
                Headers = new HeaderDictionary(),
                ContentType = contentType ?? string.Empty
            };
        }

        [Theory]
        [InlineData("foto.jpg", "image/jpeg", ".jpg", "image/jpeg")]
        [InlineData("foto.jpeg", "image/jpeg", ".jpg", "image/jpeg")]
        public void ValidarImagenEstandar_JpegYJpgeValidos_RetornaValido(string nombre, string mime, string extEsperada, string mimeEsperado)
        {
            var resultado = ArchivoValidador.ValidarImagenEstandar(CrearArchivo(BytesJpeg, nombre, mime), MaxImagen);

            resultado.EsValido.Should().BeTrue();
            resultado.ExtensionCanonica.Should().Be(extEsperada);
            resultado.ContentTypeCanonico.Should().Be(mimeEsperado);
        }

        [Fact]
        public void ValidarImagenEstandar_PngYPortapapelesSinExtension_RetornaValido()
        {
            var conExtension = ArchivoValidador.ValidarImagenEstandar(CrearArchivo(BytesPng, "casa.png", "image/png"), MaxImagen);
            var portapapeles = ArchivoValidador.ValidarImagenEstandar(CrearArchivo(BytesPng, "", "image/png"), MaxImagen);

            conExtension.EsValido.Should().BeTrue();
            conExtension.ExtensionCanonica.Should().Be(".png");
            conExtension.ContentTypeCanonico.Should().Be("image/png");

            portapapeles.EsValido.Should().BeTrue();
            portapapeles.ExtensionCanonica.Should().Be(".png");
            portapapeles.ContentTypeCanonico.Should().Be("image/png");
        }

        [Fact]
        public void ValidarImagenEstandar_WebpValido_RetornaValido()
        {
            var resultado = ArchivoValidador.ValidarImagenEstandar(CrearArchivo(BytesWebp, "fachada.webp", "image/webp"), MaxImagen);

            resultado.EsValido.Should().BeTrue();
            resultado.ExtensionCanonica.Should().Be(".webp");
            resultado.ContentTypeCanonico.Should().Be("image/webp");
        }

        [Fact]
        public void ValidarImagenEstandar_GifYBmpRechazados()
        {
            var gif = ArchivoValidador.ValidarImagenEstandar(CrearArchivo(BytesGif, "anim.gif", "image/gif"), MaxImagen);
            var bmp = ArchivoValidador.ValidarImagenEstandar(CrearArchivo(BytesBmp, "mapa.bmp", "image/bmp"), MaxImagen);

            gif.EsValido.Should().BeFalse();
            bmp.EsValido.Should().BeFalse();
        }

        [Fact]
        public void ValidarImagenEstandar_SvgConYSinExtension_Rechazado()
        {
            var svgBytes = Encoding.UTF8.GetBytes("<svg xmlns=\"http://www.w3.org/2000/svg\"><script>alert(1)</script></svg>");

            var conExt = ArchivoValidador.ValidarImagenEstandar(CrearArchivo(svgBytes, "vector.svg", "image/svg+xml"), MaxImagen);
            var sinExt = ArchivoValidador.ValidarImagenEstandar(CrearArchivo(svgBytes, "", "image/svg+xml"), MaxImagen);

            conExt.EsValido.Should().BeFalse();
            sinExt.EsValido.Should().BeFalse();
        }

        [Fact]
        public void ValidarImagenEstandar_EjecutableOHtmlRenombrado_Rechazado()
        {
            var exe = new byte[] { 0x4D, 0x5A, 0x90, 0x00, 0x03, 0x00, 0x00, 0x00 };
            var html = Encoding.UTF8.GetBytes("<html><script>alert(1)</script></html>");

            ArchivoValidador.ValidarImagenEstandar(CrearArchivo(exe, "foto.jpg", "image/jpeg"), MaxImagen).EsValido.Should().BeFalse();
            ArchivoValidador.ValidarImagenEstandar(CrearArchivo(html, "foto.png", "image/png"), MaxImagen).EsValido.Should().BeFalse();
        }

        [Fact]
        public void ValidarImagenEstandar_FirmaPngConExtensionJpg_Rechazado()
        {
            var resultado = ArchivoValidador.ValidarImagenEstandar(CrearArchivo(BytesPng, "disfraz.jpg", "image/jpeg"), MaxImagen);

            resultado.EsValido.Should().BeFalse();
        }

        [Fact]
        public void ValidarDocumentoEstandar_PdfJpgPngValidos_RetornaValido()
        {
            var pdf = ArchivoValidador.ValidarDocumentoEstandar(CrearArchivo(BytesPdf, "escritura.pdf", "application/pdf"), MaxDocumento);
            var jpg = ArchivoValidador.ValidarDocumentoEstandar(CrearArchivo(BytesJpeg, "cedula.jpeg", "image/jpeg"), MaxDocumento);
            var png = ArchivoValidador.ValidarDocumentoEstandar(CrearArchivo(BytesPng, "certificado.png", "image/png"), MaxDocumento);

            pdf.EsValido.Should().BeTrue();
            pdf.ContentTypeCanonico.Should().Be("application/pdf");

            jpg.EsValido.Should().BeTrue();
            jpg.ContentTypeCanonico.Should().Be("image/jpeg");

            png.EsValido.Should().BeTrue();
            png.ContentTypeCanonico.Should().Be("image/png");
        }

        [Fact]
        public void ValidarDocumentoEstandar_WebpRechazado()
        {
            var resultado = ArchivoValidador.ValidarDocumentoEstandar(CrearArchivo(BytesWebp, "doc.webp", "image/webp"), MaxDocumento);

            resultado.EsValido.Should().BeFalse();
        }

        [Fact]
        public void ValidarDocumentoEstandar_FalsificadosYSinExtension_Rechazados()
        {
            var exe = new byte[] { 0x4D, 0x5A, 0x90, 0x00, 0x03, 0x00 };
            var texto = Encoding.UTF8.GetBytes("texto plano falso");
            var svg = Encoding.UTF8.GetBytes("<svg></svg>");

            ArchivoValidador.ValidarDocumentoEstandar(CrearArchivo(exe, "tradicion.pdf", "application/pdf"), MaxDocumento).EsValido.Should().BeFalse();
            ArchivoValidador.ValidarDocumentoEstandar(CrearArchivo(texto, "tradicion.pdf", "application/pdf"), MaxDocumento).EsValido.Should().BeFalse();
            ArchivoValidador.ValidarDocumentoEstandar(CrearArchivo(svg, "escaneo.png", "image/png"), MaxDocumento).EsValido.Should().BeFalse();
            ArchivoValidador.ValidarDocumentoEstandar(CrearArchivo(BytesPdf, "sinextension", "application/pdf"), MaxDocumento).EsValido.Should().BeFalse();
        }
    }
}
