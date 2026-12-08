using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Extensions;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using rever.Controllers;
using rever.Dtos;
using rever.Models;
using rever.Repositories.Interfaces;
using rever.Tests.Helpers;
using Xunit;

namespace rever.Tests.Controllers
{
    public class DocumentoInmuebleControllerTest
    {
        private readonly Mock<IDocumentoInmuebleRepository> _docRepoMock;
        private readonly Mock<ITipoDocumentoRepository> _tipoRepoMock;
        private readonly Mock<IInmuebleRepository> _inmuebleRepoMock;
        private readonly Mock<IBlobStorageService> _blobMock;
        private readonly Mock<IEmailService> _emailMock;
        private readonly DocumentoInmuebleController _sut;

        public DocumentoInmuebleControllerTest()
        {
            _docRepoMock = new Mock<IDocumentoInmuebleRepository>();
            _tipoRepoMock = new Mock<ITipoDocumentoRepository>();
            _inmuebleRepoMock = new Mock<IInmuebleRepository>();
            _blobMock = new Mock<IBlobStorageService>();
            _emailMock = new Mock<IEmailService>();

            _blobMock.Setup(b => b.EstaConfigurado()).Returns(true);

            _sut = new DocumentoInmuebleController(
                _docRepoMock.Object,
                _tipoRepoMock.Object,
                _inmuebleRepoMock.Object,
                _blobMock.Object,
                _emailMock.Object);

            ControllerTestHelper.AsignarUsuario(_sut, ControllerTestHelper.CrearUsuario(7, ControllerTestHelper.RolUsuario));
        }

        private static IFormFile CrearPdfPrueba(string nombre = "tradicion.pdf")
        {
            var bytes = Encoding.UTF8.GetBytes("%PDF-1.4 contenido");
            var ms = new MemoryStream(bytes);
            return new FormFile(ms, 0, bytes.Length, "archivo", nombre)
            {
                Headers = new HeaderDictionary(),
                ContentType = "application/pdf"
            };
        }

        [Fact]
        public async Task SubirDocumento_FormatoNoPermitido_RetornaBadRequest()
        {
            var bytes = Encoding.UTF8.GetBytes("exe");
            using var ms = new MemoryStream(bytes);
            var file = new FormFile(ms, 0, bytes.Length, "archivo", "malware.exe")
            {
                Headers = new HeaderDictionary(),
                ContentType = "application/octet-stream"
            };

            var result = await _sut.SubirDocumento(1, 1, file);

            var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
            objectResult.StatusCode.Should().Be(400);
        }

        [Fact]
        public async Task SubirDocumento_PdfFalsificadoOWebp_RetornaBadRequest()
        {
            var bytesFalsos = Encoding.UTF8.GetBytes("<html>falso</html>");
            using var msFalso = new MemoryStream(bytesFalsos);
            var pdfFalso = new FormFile(msFalso, 0, bytesFalsos.Length, "archivo", "escritura.pdf")
            {
                Headers = new HeaderDictionary(),
                ContentType = "application/pdf"
            };

            var bytesWebp = new byte[] { 0x52, 0x49, 0x46, 0x46, 0x24, 0x00, 0x00, 0x00, 0x57, 0x45, 0x42, 0x50 };
            using var msWebp = new MemoryStream(bytesWebp);
            var webpFile = new FormFile(msWebp, 0, bytesWebp.Length, "archivo", "doc.webp")
            {
                Headers = new HeaderDictionary(),
                ContentType = "image/webp"
            };

            var resFalso = await _sut.SubirDocumento(1, 1, pdfFalso);
            var resWebp = await _sut.SubirDocumento(1, 1, webpFile);

            resFalso.Should().BeOfType<ObjectResult>().Which.StatusCode.Should().Be(400);
            resWebp.Should().BeOfType<ObjectResult>().Which.StatusCode.Should().Be(400);
        }

        [Fact]
        public async Task SubirDocumento_InmuebleDeOtroUsuario_RetornaForbidden()
        {
            _inmuebleRepoMock.Setup(r => r.GetInmuebleById(5)).ReturnsAsync(ControllerTestHelper.CrearInmueble(50, 5));

            var result = await _sut.SubirDocumento(5, 1, CrearPdfPrueba());

            var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
            objectResult.StatusCode.Should().Be(403);
        }

        [Fact]
        public async Task SubirDocumento_NuevoValido_GuardaEnContenedorPrivadoYRetornaOk()
        {
            var inmueble = ControllerTestHelper.CrearInmueble(7, 5);
            var tipo = new TipoDocumento { IdTipoDocumento = 1, Nombre = "Certificado", EsObligatorio = true, Activo = true };

            _inmuebleRepoMock.Setup(r => r.GetInmuebleById(5)).ReturnsAsync(inmueble);
            _tipoRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(tipo);
            _blobMock.Setup(b => b.SubirDocumentoPrivadoAsync(It.IsAny<Stream>(), "tradicion.pdf", "application/pdf"))
                     .ReturnsAsync("blob_nuevo.pdf");
            _docRepoMock.Setup(r => r.GetExistentePorTipoAsync(5, 1)).ReturnsAsync((DocumentoInmueble?)null);
            _docRepoMock.Setup(r => r.PostDocumentoAsync(It.IsAny<DocumentoInmueble>())).ReturnsAsync(true);

            var result = await _sut.SubirDocumento(5, 1, CrearPdfPrueba());

            var ok = result.Should().BeOfType<OkObjectResult>().Subject;
            var respuesta = ok.Value.Should().BeOfType<DocumentoInmuebleRespuestaDto>().Subject;
            respuesta.EstadoValidacion.Should().Be("pendiente");
            respuesta.NombreTipoDocumento.Should().Be("Certificado");
            _docRepoMock.Verify(r => r.PostDocumentoAsync(It.Is<DocumentoInmueble>(d => d.UrlArchivo == "blob_nuevo.pdf")), Times.Once);
        }

        [Fact]
        public async Task SubirDocumento_ReemplazoDeRechazado_ReiniciaEstadoYEliminaBlobAnterior()
        {
            var inmueble = ControllerTestHelper.CrearInmueble(7, 5);
            var tipo = new TipoDocumento { IdTipoDocumento = 1, Nombre = "Certificado", EsObligatorio = true, Activo = true };
            var existente = new DocumentoInmueble
            {
                IdDocumento = 12,
                IdInmueble = 5,
                IdTipoDocumento = 1,
                UrlArchivo = "blob_viejo.pdf",
                EstadoValidacion = "rechazado",
                Observacion = "Borroso",
                IdRevisor = 1
            };

            _inmuebleRepoMock.Setup(r => r.GetInmuebleById(5)).ReturnsAsync(inmueble);
            _tipoRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(tipo);
            _blobMock.Setup(b => b.SubirDocumentoPrivadoAsync(It.IsAny<Stream>(), "tradicion.pdf", "application/pdf"))
                     .ReturnsAsync("blob_reemplazo.pdf");
            _docRepoMock.Setup(r => r.GetExistentePorTipoAsync(5, 1)).ReturnsAsync(existente);
            _docRepoMock.Setup(r => r.PutDocumentoAsync(existente)).ReturnsAsync(true);

            var result = await _sut.SubirDocumento(5, 1, CrearPdfPrueba());

            var ok = result.Should().BeOfType<OkObjectResult>().Subject;
            var respuesta = ok.Value.Should().BeOfType<DocumentoInmuebleRespuestaDto>().Subject;
            respuesta.EstadoValidacion.Should().Be("pendiente");
            respuesta.Observacion.Should().BeNull();
            _blobMock.Verify(b => b.EliminarDocumentoPrivadoAsync("blob_viejo.pdf"), Times.Once);
        }

        [Fact]
        public async Task RevisarDocumento_RechazadoSinObservacion_RetornaBadRequest()
        {
            ControllerTestHelper.AsignarUsuario(_sut, ControllerTestHelper.CrearUsuario(1, ControllerTestHelper.RolAdmin));

            var result = await _sut.RevisarDocumento(10, new RevisarDocumentoDto { EstadoValidacion = "rechazado", Observacion = " " });

            var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
            objectResult.StatusCode.Should().Be(400);
        }

        [Fact]
        public async Task RevisarDocumento_Aprobado_ActualizaYEnviaCorreo()
        {
            ControllerTestHelper.AsignarUsuario(_sut, ControllerTestHelper.CrearUsuario(1, ControllerTestHelper.RolAdmin));

            var inmueble = ControllerTestHelper.CrearInmueble(7, 5);
            inmueble.Usuario = new Usuario
            {
                IdUsuario = 7,
                Nombre = "Carlos",
                Correo = "carlos@rever.com",
                Contraseña = "hash",
                Telefono = "3001112233",
                IdRol = 2
            };

            var doc = new DocumentoInmueble
            {
                IdDocumento = 10,
                IdInmueble = 5,
                IdTipoDocumento = 1,
                UrlArchivo = "tradicion.pdf",
                EstadoValidacion = "pendiente",
                Inmueble = inmueble,
                TipoDocumento = new TipoDocumento { IdTipoDocumento = 1, Nombre = "Certificado", EsObligatorio = true }
            };

            _docRepoMock.Setup(r => r.GetByIdAsync(10)).ReturnsAsync(doc);
            _docRepoMock.Setup(r => r.PutDocumentoAsync(doc)).ReturnsAsync(true);

            var result = await _sut.RevisarDocumento(10, new RevisarDocumentoDto { EstadoValidacion = "aprobado" });

            var ok = result.Should().BeOfType<OkObjectResult>().Subject;
            var respuesta = ok.Value.Should().BeOfType<DocumentoInmuebleRespuestaDto>().Subject;
            respuesta.EstadoValidacion.Should().Be("aprobado");
            respuesta.IdRevisor.Should().Be(1);
            _emailMock.Verify(e => e.SendEmailAsync("carlos@rever.com", It.IsAny<string>(), It.IsAny<string>()), Times.Once);
        }

        [Fact]
        public async Task DescargarDocumento_UsuarioAjeno_RetornaForbidden()
        {
            var inmueble = ControllerTestHelper.CrearInmueble(50, 5);
            var doc = new DocumentoInmueble
            {
                IdDocumento = 10,
                IdInmueble = 5,
                IdTipoDocumento = 1,
                UrlArchivo = "secreto.pdf",
                Inmueble = inmueble
            };
            _docRepoMock.Setup(r => r.GetByIdAsync(10)).ReturnsAsync(doc);

            var result = await _sut.DescargarDocumento(10);

            var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
            objectResult.StatusCode.Should().Be(403);
        }

        [Fact]
        public async Task DescargarDocumento_Dueno_RetornaFileStream()
        {
            var inmueble = ControllerTestHelper.CrearInmueble(7, 5);
            var doc = new DocumentoInmueble
            {
                IdDocumento = 10,
                IdInmueble = 5,
                IdTipoDocumento = 1,
                UrlArchivo = "secreto.pdf",
                NombreOriginal = "escritura.pdf",
                Inmueble = inmueble
            };

            _docRepoMock.Setup(r => r.GetByIdAsync(10)).ReturnsAsync(doc);
            _blobMock.Setup(b => b.DescargarDocumentoPrivadoAsync("secreto.pdf"))
                     .ReturnsAsync((new MemoryStream(Encoding.UTF8.GetBytes("pdf")), "application/pdf", "secreto.pdf"));

            var result = await _sut.DescargarDocumento(10);

            var fileResult = result.Should().BeOfType<FileStreamResult>().Subject;
            fileResult.ContentType.Should().Be("application/pdf");
            fileResult.FileDownloadName.Should().Be("escritura.pdf");
        }
    }
}
