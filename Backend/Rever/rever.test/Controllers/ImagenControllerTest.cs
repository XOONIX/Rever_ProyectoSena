using Azure;
using Extensions;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Moq;
using rever.Controllers;
using rever.Models;
using rever.Repositories.Interfaces;
using rever.Tests.Helpers;
using System.IO;
using System.Text;
using Xunit;

namespace rever.Tests.Controllers
{
    public class ImagenControllerTest
    {
        private readonly Mock<IImagenRepository> _imagenRepositoryMock;
        private readonly Mock<IInmuebleRepository> _inmuebleRepositoryMock;
        private readonly ImagenController _sut; // System Under Test

        public ImagenControllerTest()
        {
            // 1. Mocks de las dos dependencias
            _imagenRepositoryMock = new Mock<IImagenRepository>();
            _inmuebleRepositoryMock = new Mock<IInmuebleRepository>();

            // 2. Controlador con los repositorios simulados
            _sut = new ImagenController(_imagenRepositoryMock.Object, _inmuebleRepositoryMock.Object);

            // 3. Usuario NO admin con id 7 por defecto (dueño de los inmuebles de prueba)
            ControllerTestHelper.AsignarUsuario(_sut, ControllerTestHelper.CrearUsuario(7, ControllerTestHelper.RolUsuario));
        }

        // Inmueble tiene miembros 'required'; este método los llena todos y solo
        // deja variable lo que importa en los tests: el dueño (IdUsuario).
        private static Inmueble CrearInmueble(int idUsuario)
        {
            return new Inmueble
            {
                IdUsuario = idUsuario,
                Titulo = "Inmueble de prueba",
                Descripcion = "Descripción de prueba",
                Direccion = "Calle 1 # 2-3",
                IdLocalidad = 1,
                Habitaciones = 1,
                Baños = 1,
                MetrosCuadrados = 50,
                Latitud = 0,
                Longitud = 0
            };
        }

        #region Pruebas de ListarImagen (GET)

        [Fact]
        public async Task ListarImagen_ExistenRegistros_RetornaOkConLista()
        {
            // --- ARRANGE ---
            var listaEsperada = new List<Imagen>
            {
                new Imagen { IdImagen = 1, Url = "https://img.test/1.jpg", IdInmueble = 1 },
                new Imagen { IdImagen = 2, Url = "https://img.test/2.jpg", IdInmueble = 1 }
            };

            _imagenRepositoryMock
                .Setup(r => r.GetImagen())
                .ReturnsAsync(listaEsperada);

            // --- ACT ---
            var result = await _sut.ListarImagen();

            // --- ASSERT ---
            var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
            objectResult.StatusCode.Should().Be(200);
            objectResult.Value.Should().BeEquivalentTo(listaEsperada);
        }

        [Fact]
        public async Task ListarImagen_ListaNula_RetornaNotFound()
        {
            // --- ARRANGE ---
            _imagenRepositoryMock
                .Setup(r => r.GetImagen())
                .ReturnsAsync((List<Imagen>?)null);

            // --- ACT ---
            var result = await _sut.ListarImagen();

            // --- ASSERT ---
            var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
            objectResult.StatusCode.Should().Be(404);
            objectResult.Value.Should().Be("404: No se encontraron imágenes registradas.");
        }

        [Fact]
        public async Task ListarImagen_RepositorioLanzaExcepcion_RetornaError500()
        {
            // --- ARRANGE ---
            _imagenRepositoryMock
                .Setup(r => r.GetImagen())
                .ThrowsAsync(new Exception("Fallo de BD"));

            // --- ACT ---
            var result = await _sut.ListarImagen();

            // --- ASSERT ---
            var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
            objectResult.StatusCode.Should().Be(500);
            objectResult.Value.Should().Be("500 Error Interno: Fallo de BD");
        }

        #endregion

        #region Pruebas de ObtenerImagen (GET por ID)

        [Fact]
        public async Task ObtenerImagen_IdInvalido_RetornaBadRequest()
        {
            // --- ACT ---
            var result = await _sut.ObtenerImagen(0);

            // --- ASSERT ---
            var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
            objectResult.StatusCode.Should().Be(400);
            objectResult.Value.Should().Be("400: El ID proporcionado no es válido.");
        }

        [Fact]
        public async Task ObtenerImagen_NoExiste_RetornaNotFound()
        {
            // --- ARRANGE ---
            int idBusqueda = 99;
            _imagenRepositoryMock
                .Setup(r => r.GetImagenById(idBusqueda))
                .ReturnsAsync((Imagen?)null);

            // --- ACT ---
            var result = await _sut.ObtenerImagen(idBusqueda);

            // --- ASSERT ---
            var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
            objectResult.StatusCode.Should().Be(404);
            objectResult.Value.Should().Be($"404: No se encontró la imagen con ID {idBusqueda}.");
        }

        [Fact]
        public async Task ObtenerImagen_Existe_RetornaOkConObjeto()
        {
            // --- ARRANGE ---
            int idBusqueda = 1;
            var imagenDb = new Imagen { IdImagen = 1, Url = "https://img.test/1.jpg", IdInmueble = 1 };

            _imagenRepositoryMock
                .Setup(r => r.GetImagenById(idBusqueda))
                .ReturnsAsync(imagenDb);

            // --- ACT ---
            var result = await _sut.ObtenerImagen(idBusqueda);

            // --- ASSERT ---
            var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
            objectResult.StatusCode.Should().Be(200);
            objectResult.Value.Should().BeEquivalentTo(imagenDb);
        }

        #endregion

        #region Pruebas de CrearImagen (POST)

        [Fact]
        public async Task CrearImagen_ObjetoNulo_RetornaBadRequest()
        {
            // --- ACT ---
            var result = await _sut.CrearImagen(null!);

            // --- ASSERT ---
            var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
            objectResult.StatusCode.Should().Be(400);
            objectResult.Value.Should().Be("400: Los datos de la imagen no pueden ser nulos.");
        }

        [Fact]
        public async Task CrearImagen_IdInmuebleInvalido_RetornaBadRequest()
        {
            // --- ARRANGE ---
            var imagen = new Imagen { Url = "https://img.test/x.jpg", IdInmueble = 0 };

            // --- ACT ---
            var result = await _sut.CrearImagen(imagen);

            // --- ASSERT ---
            var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
            objectResult.StatusCode.Should().Be(400);
            objectResult.Value.Should().Be("400: Los datos de la imagen no pueden ser nulos.");
        }

        [Fact]
        public async Task CrearImagen_InmuebleNoExiste_RetornaNotFound()
        {
            // --- ARRANGE ---
            var imagen = new Imagen { Url = "https://img.test/x.jpg", IdInmueble = 5 };

            _inmuebleRepositoryMock
                .Setup(r => r.GetInmuebleById(5))
                .ReturnsAsync((Inmueble?)null);

            // --- ACT ---
            var result = await _sut.CrearImagen(imagen);

            // --- ASSERT ---
            var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
            objectResult.StatusCode.Should().Be(404);
            objectResult.Value.Should().Be("404: El inmueble con ID 5 no existe.");
        }

        [Fact]
        public async Task CrearImagen_InmuebleDeOtroUsuario_RetornaForbidden()
        {
            // --- ARRANGE --- (el usuario es el 7, el dueño es el 50)
            var imagen = new Imagen { Url = "https://img.test/x.jpg", IdInmueble = 5 };

            _inmuebleRepositoryMock
                .Setup(r => r.GetInmuebleById(5))
                .ReturnsAsync(CrearInmueble(50));

            // --- ACT ---
            var result = await _sut.CrearImagen(imagen);

            // --- ASSERT ---
            var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
            objectResult.StatusCode.Should().Be(403);
            objectResult.Value.Should().Be("403: No puedes agregar imágenes a un inmueble que no es tuyo.");
            _imagenRepositoryMock.Verify(r => r.PostImagen(It.IsAny<Imagen>()), Times.Never);
        }

        [Fact]
        public async Task CrearImagen_UsuarioEsDueno_RetornaOk()
        {
            // --- ARRANGE ---
            var imagen = new Imagen { Url = "https://img.test/x.jpg", IdInmueble = 5 };

            _inmuebleRepositoryMock
                .Setup(r => r.GetInmuebleById(5))
                .ReturnsAsync(CrearInmueble(7));

            _imagenRepositoryMock
                .Setup(r => r.PostImagen(imagen))
                .ReturnsAsync(true); // El repositorio retorna bool (Task<bool>)

            // --- ACT ---
            var result = await _sut.CrearImagen(imagen);

            // --- ASSERT ---
            var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
            objectResult.StatusCode.Should().Be(200);

            var resultadoBooleano = objectResult.Value.Should().BeOfType<bool>().Subject;
            resultadoBooleano.Should().BeTrue();
        }

        [Fact]
        public async Task CrearImagen_UsuarioAdminInmuebleAjeno_RetornaOk()
        {
            // --- ARRANGE ---
            ControllerTestHelper.AsignarUsuario(_sut, ControllerTestHelper.CrearUsuario(1, ControllerTestHelper.RolAdmin));
            var imagen = new Imagen { Url = "https://img.test/x.jpg", IdInmueble = 5 };

            _inmuebleRepositoryMock
                .Setup(r => r.GetInmuebleById(5))
                .ReturnsAsync(CrearInmueble(50));

            _imagenRepositoryMock
                .Setup(r => r.PostImagen(imagen))
                .ReturnsAsync(true);

            // --- ACT ---
            var result = await _sut.CrearImagen(imagen);

            // --- ASSERT ---
            var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
            objectResult.StatusCode.Should().Be(200);
        }

        [Fact]
        public async Task CrearImagen_RepositorioLanzaExcepcion_RetornaError500()
        {
            // --- ARRANGE ---
            _inmuebleRepositoryMock
                .Setup(r => r.GetInmuebleById(It.IsAny<int>()))
                .ThrowsAsync(new Exception("Fallo de BD"));

            // --- ACT ---
            var result = await _sut.CrearImagen(new Imagen { Url = "x", IdInmueble = 5 });

            // --- ASSERT ---
            var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
            objectResult.StatusCode.Should().Be(500);
            objectResult.Value.Should().Be("500 Error Interno: Fallo de BD");
        }

        #endregion

        #region Pruebas de ActualizarImagen (PUT)

        [Fact]
        public async Task ActualizarImagen_ObjetoNulo_RetornaBadRequest()
        {
            // --- ACT ---
            var result = await _sut.ActualizarImagen(null!);

            // --- ASSERT ---
            var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
            objectResult.StatusCode.Should().Be(400);
            objectResult.Value.Should().Be("400: Los datos para actualizar o el ID no son válidos.");
        }

        [Fact]
        public async Task ActualizarImagen_IdInvalido_RetornaBadRequest()
        {
            // --- ARRANGE ---
            var imagenInvalida = new Imagen { IdImagen = 0, Url = "x", IdInmueble = 1 };

            // --- ACT ---
            var result = await _sut.ActualizarImagen(imagenInvalida);

            // --- ASSERT ---
            var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
            objectResult.StatusCode.Should().Be(400);
            objectResult.Value.Should().Be("400: Los datos para actualizar o el ID no son válidos.");
        }

        [Fact]
        public async Task ActualizarImagen_NoExiste_RetornaNotFound()
        {
            // --- ARRANGE ---
            var imagen = new Imagen { IdImagen = 3, Url = "x", IdInmueble = 5 };

            _imagenRepositoryMock
                .Setup(r => r.GetImagenById(3))
                .ReturnsAsync((Imagen?)null);

            // --- ACT ---
            var result = await _sut.ActualizarImagen(imagen);

            // --- ASSERT ---
            var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
            objectResult.StatusCode.Should().Be(404);
            objectResult.Value.Should().Be("404: No se puede actualizar. La imagen con ID 3 no existe.");
        }

        [Fact]
        public async Task ActualizarImagen_InmuebleNoExiste_RetornaForbidden()
        {
            // --- ARRANGE ---
            var exist = new Imagen { IdImagen = 3, Url = "a.jpg", IdInmueble = 5 };
            var imagen = new Imagen { IdImagen = 3, Url = "b.jpg", IdInmueble = 5 };

            _imagenRepositoryMock
                .Setup(r => r.GetImagenById(3))
                .ReturnsAsync(exist);

            _inmuebleRepositoryMock
                .Setup(r => r.GetInmuebleById(5))
                .ReturnsAsync((Inmueble?)null);

            // --- ACT ---
            var result = await _sut.ActualizarImagen(imagen);

            // --- ASSERT ---
            var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
            objectResult.StatusCode.Should().Be(403);
            objectResult.Value.Should().Be("403: No puedes modificar imágenes de un inmueble que no es tuyo.");
        }

        [Fact]
        public async Task ActualizarImagen_InmuebleDeOtroUsuario_RetornaForbidden()
        {
            // --- ARRANGE ---
            var exist = new Imagen { IdImagen = 3, Url = "a.jpg", IdInmueble = 5 };
            var imagen = new Imagen { IdImagen = 3, Url = "b.jpg", IdInmueble = 5 };

            _imagenRepositoryMock
                .Setup(r => r.GetImagenById(3))
                .ReturnsAsync(exist);

            _inmuebleRepositoryMock
                .Setup(r => r.GetInmuebleById(5))
                .ReturnsAsync(CrearInmueble(50));

            // --- ACT ---
            var result = await _sut.ActualizarImagen(imagen);

            // --- ASSERT ---
            var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
            objectResult.StatusCode.Should().Be(403);
            objectResult.Value.Should().Be("403: No puedes modificar imágenes de un inmueble que no es tuyo.");
            _imagenRepositoryMock.Verify(r => r.PutImagen(It.IsAny<Imagen>()), Times.Never);
        }

        [Fact]
        public async Task ActualizarImagen_Valido_RetornaOk()
        {
            // --- ARRANGE ---
            var exist = new Imagen { IdImagen = 3, Url = "a.jpg", IdInmueble = 5 };
            var aActualizar = new Imagen { IdImagen = 3, Url = "b.jpg", IdInmueble = 5 };

            _imagenRepositoryMock
                .Setup(r => r.GetImagenById(3))
                .ReturnsAsync(exist);

            _inmuebleRepositoryMock
                .Setup(r => r.GetInmuebleById(5))
                .ReturnsAsync(CrearInmueble(7));

            _imagenRepositoryMock
                .Setup(r => r.PutImagen(It.IsAny<Imagen>()))
                .ReturnsAsync(true);

            // --- ACT ---
            var result = await _sut.ActualizarImagen(aActualizar);

            // --- ASSERT ---
            var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
            objectResult.StatusCode.Should().Be(200);
            _imagenRepositoryMock.Verify(r => r.PutImagen(It.Is<Imagen>(i => i.Url == "b.jpg")), Times.Once);
        }

        #endregion

        #region Pruebas de DeleteImagen (DELETE)

        [Fact]
        public async Task DeleteImagen_IdInvalido_RetornaBadRequest()
        {
            // --- ACT ---
            var result = await _sut.DeleteImagen(0);

            // --- ASSERT ---
            var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
            objectResult.StatusCode.Should().Be(400);
            objectResult.Value.Should().Be("400: El ID de la imagen no es válido.");
        }

        [Fact]
        public async Task DeleteImagen_NoExiste_RetornaNotFound()
        {
            // --- ARRANGE ---
            int idBorrar = 88;

            _imagenRepositoryMock
                .Setup(r => r.GetImagenById(idBorrar))
                .ReturnsAsync((Imagen?)null);

            // --- ACT ---
            var result = await _sut.DeleteImagen(idBorrar);

            // --- ASSERT ---
            var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
            objectResult.StatusCode.Should().Be(404);
            objectResult.Value.Should().Be($"404: No se puede eliminar. La imagen con ID {idBorrar} no existe.");
        }

        [Fact]
        public async Task DeleteImagen_InmuebleDeOtroUsuario_RetornaForbidden()
        {
            // --- ARRANGE ---
            int idBorrar = 2;
            var imagenExistente = new Imagen { IdImagen = 2, Url = "a.jpg", IdInmueble = 5 };

            _imagenRepositoryMock
                .Setup(r => r.GetImagenById(idBorrar))
                .ReturnsAsync(imagenExistente);

            _inmuebleRepositoryMock
                .Setup(r => r.GetInmuebleById(5))
                .ReturnsAsync(CrearInmueble(50));

            // --- ACT ---
            var result = await _sut.DeleteImagen(idBorrar);

            // --- ASSERT ---
            var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
            objectResult.StatusCode.Should().Be(403);
            objectResult.Value.Should().Be("403: No puedes eliminar imágenes de un inmueble que no es tuyo.");
            _imagenRepositoryMock.Verify(r => r.DeleteImagen(It.IsAny<Imagen>()), Times.Never);
        }

        [Fact]
        public async Task DeleteImagen_Existe_EliminaYRetornaOk()
        {
            // --- ARRANGE ---
            int idBorrar = 2;
            var imagenExistente = new Imagen { IdImagen = 2, Url = "a.jpg", IdInmueble = 5 };

            _imagenRepositoryMock
                .Setup(r => r.GetImagenById(idBorrar))
                .ReturnsAsync(imagenExistente);

            _inmuebleRepositoryMock
                .Setup(r => r.GetInmuebleById(5))
                .ReturnsAsync(CrearInmueble(7));

            _imagenRepositoryMock
                .Setup(r => r.DeleteImagen(imagenExistente))
                .ReturnsAsync(true);

            // --- ACT ---
            var result = await _sut.DeleteImagen(idBorrar);

            // --- ASSERT ---
            var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
            objectResult.StatusCode.Should().Be(200);
            _imagenRepositoryMock.Verify(r => r.DeleteImagen(imagenExistente), Times.Once);
        }

        [Fact]
        public async Task DeleteImagen_RepositorioLanzaExcepcion_RetornaError500Generico()
        {
            // --- ARRANGE ---
            _imagenRepositoryMock
                .Setup(r => r.GetImagenById(It.IsAny<int>()))
                .ThrowsAsync(new Exception("Fallo de BD"));

            // --- ACT ---
            var result = await _sut.DeleteImagen(1);

            // --- ASSERT ---
            var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
            objectResult.StatusCode.Should().Be(500);
            objectResult.Value.Should().Be("500: Error interno del servidor.");
        }

        [Fact]
        public async Task DeleteImagen_ConBlobService_InvocaEliminacionEnBlobStorage()
        {
            // --- ARRANGE ---
            int idBorrar = 2;
            var urlEsperada = "https://reverimg.blob.core.windows.net/imagenes/foto123.png";
            var imagenExistente = new Imagen { IdImagen = idBorrar, Url = urlEsperada, IdInmueble = 5 };

            var blobMock = new Mock<IBlobStorageService>();
            blobMock.Setup(b => b.EliminarImagenPorUrlAsync(urlEsperada)).Returns(Task.CompletedTask);

            var controller = new ImagenController(_imagenRepositoryMock.Object, _inmuebleRepositoryMock.Object, blobMock.Object);
            ControllerTestHelper.AsignarUsuario(controller, ControllerTestHelper.CrearUsuario(7, ControllerTestHelper.RolUsuario));

            _imagenRepositoryMock
                .Setup(r => r.GetImagenById(idBorrar))
                .ReturnsAsync(imagenExistente);

            _inmuebleRepositoryMock
                .Setup(r => r.GetInmuebleById(5))
                .ReturnsAsync(CrearInmueble(7));

            _imagenRepositoryMock
                .Setup(r => r.DeleteImagen(imagenExistente))
                .ReturnsAsync(true);

            // --- ACT ---
            var result = await controller.DeleteImagen(idBorrar);

            // --- ASSERT ---
            var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
            objectResult.StatusCode.Should().Be(200);
            blobMock.Verify(b => b.EliminarImagenPorUrlAsync(urlEsperada), Times.Once);
        }

        #endregion

        #region Pruebas de SubirImagen (POST subir)

        [Fact]
        public async Task SubirImagen_ArchivoNulo_RetornaBadRequest()
        {
            var result = await _sut.SubirImagen(null);

            var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
            objectResult.StatusCode.Should().Be(400);
        }

        [Fact]
        public async Task SubirImagen_SuperaTamanoMaximo_RetornaBadRequest()
        {
            var fileMock = new Mock<IFormFile>();
            fileMock.Setup(f => f.Length).Returns(11 * 1024 * 1024);
            fileMock.Setup(f => f.FileName).Returns("grande.png");
            fileMock.Setup(f => f.ContentType).Returns("image/png");

            var result = await _sut.SubirImagen(fileMock.Object);

            var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
            objectResult.StatusCode.Should().Be(400);
        }

        [Fact]
        public async Task SubirImagen_FormatoInvalido_RetornaBadRequest()
        {
            var bytes = Encoding.UTF8.GetBytes("no es imagen");
            using var ms = new MemoryStream(bytes);
            var formFile = new FormFile(ms, 0, bytes.Length, "archivo", "documento.pdf")
            {
                Headers = new HeaderDictionary(),
                ContentType = "application/pdf"
            };

            var result = await _sut.SubirImagen(formFile);

            var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
            objectResult.StatusCode.Should().Be(400);
        }

        [Fact]
        public async Task SubirImagen_SinAzureStorageConfigurado_Retorna503()
        {
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["AzureStorage:ConnectionString"] = "" })
                .Build();
            var controller = new ImagenController(_imagenRepositoryMock.Object, _inmuebleRepositoryMock.Object, configuration: config);

            var bytes = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
            using var ms = new MemoryStream(bytes);
            var formFile = new FormFile(ms, 0, bytes.Length, "archivo", "foto.png")
            {
                Headers = new HeaderDictionary(),
                ContentType = "image/png"
            };

            var result = await controller.SubirImagen(formFile);

            var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
            objectResult.StatusCode.Should().Be(503);
        }

        [Fact]
        public async Task SubirImagen_ValidaConAzureBlobStorage_RetornaOkConUrl()
        {
            var urlEsperada = "https://reverimg.blob.core.windows.net/imagenes/apartamento.png";
            var blobMock = new Mock<IBlobStorageService>();
            blobMock.Setup(b => b.EstaConfigurado()).Returns(true);
            blobMock.Setup(b => b.SubirImagenAsync(It.IsAny<Stream>(), "apartamento.png", "image/png"))
                    .ReturnsAsync(urlEsperada);

            var controller = new ImagenController(
                _imagenRepositoryMock.Object,
                _inmuebleRepositoryMock.Object,
                blobMock.Object);

            var bytes = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
            using var ms = new MemoryStream(bytes);
            var formFile = new FormFile(ms, 0, bytes.Length, "archivo", "apartamento.png")
            {
                Headers = new HeaderDictionary(),
                ContentType = "image/png"
            };

            var result = await controller.SubirImagen(formFile);

            var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
            var json = System.Text.Json.JsonSerializer.Serialize(okResult.Value);
            json.Should().Contain(urlEsperada);
        }

        [Fact]
        public async Task SubirImagen_ErrorDeAzure_Retorna502()
        {
            var blobMock = new Mock<IBlobStorageService>();
            blobMock.Setup(b => b.EstaConfigurado()).Returns(true);
            blobMock.Setup(b => b.SubirImagenAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string?>()))
                    .ThrowsAsync(new RequestFailedException(403, "Acceso denegado"));

            var controller = new ImagenController(
                _imagenRepositoryMock.Object,
                _inmuebleRepositoryMock.Object,
                blobMock.Object);

            var bytes = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
            using var ms = new MemoryStream(bytes);
            var formFile = new FormFile(ms, 0, bytes.Length, "archivo", "apartamento.png")
            {
                Headers = new HeaderDictionary(),
                ContentType = "image/png"
            };

            var result = await controller.SubirImagen(formFile);

            var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
            objectResult.StatusCode.Should().Be(502);
        }

        [Fact]
        public async Task SubirImagen_ArchivoFalsificadoOSvgSinExtension_RetornaBadRequest()
        {
            var bytesFalsos = Encoding.UTF8.GetBytes("MZ-no-es-jpg");
            using var msFalso = new MemoryStream(bytesFalsos);
            var jpgFalso = new FormFile(msFalso, 0, bytesFalsos.Length, "archivo", "malware.jpg")
            {
                Headers = new HeaderDictionary(),
                ContentType = "image/jpeg"
            };

            var svgBytes = Encoding.UTF8.GetBytes("<svg xmlns=\"http://www.w3.org/2000/svg\"></svg>");
            using var msSvg = new MemoryStream(svgBytes);
            var svgSinExt = new FormFile(msSvg, 0, svgBytes.Length, "archivo", "imagen")
            {
                Headers = new HeaderDictionary(),
                ContentType = "image/svg+xml"
            };

            var resFalso = await _sut.SubirImagen(jpgFalso);
            var resSvg = await _sut.SubirImagen(svgSinExt);

            resFalso.Should().BeOfType<ObjectResult>().Which.StatusCode.Should().Be(400);
            resSvg.Should().BeOfType<ObjectResult>().Which.StatusCode.Should().Be(400);
        }

        #endregion

        #region Pruebas de BlobStorageService

        [Fact]
        public void BlobStorageService_EstaConfigurado_RetornaFalseCuandoEstaVacio()
        {
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["AzureStorage:ConnectionString"] = "" })
                .Build();
            var service = new BlobStorageService(config);

            service.EstaConfigurado().Should().BeFalse();
        }

        [Fact]
        public void BlobStorageService_EstaConfigurado_RetornaTrueCuandoTieneCadena()
        {
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["AzureStorage:ConnectionString"] = "DefaultEndpointsProtocol=https;AccountName=reverimg;AccountKey=ZmFrZUtleQ==;EndpointSuffix=core.windows.net"
                })
                .Build();
            var service = new BlobStorageService(config);

            service.EstaConfigurado().Should().BeTrue();
        }

        [Fact]
        public async Task BlobStorageService_EliminarImagenPorUrlAsync_NoFallaConConfigVaciaOUrlExterna()
        {
            var configVacia = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["AzureStorage:ConnectionString"] = "" })
                .Build();
            var serviceSinConfig = new BlobStorageService(configVacia);

            await serviceSinConfig.Invoking(s => s.EliminarImagenPorUrlAsync("https://reverimg.blob.core.windows.net/imagenes/test.png"))
                .Should().NotThrowAsync();

            var configValida = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["AzureStorage:ConnectionString"] = "DefaultEndpointsProtocol=https;AccountName=reverimg;AccountKey=ZmFrZUtleQ==;EndpointSuffix=core.windows.net",
                    ["AzureStorage:Container"] = "imagenes"
                })
                .Build();
            var serviceConConfig = new BlobStorageService(configValida);

            await serviceConConfig.Invoking(s => s.EliminarImagenPorUrlAsync("https://externo.com/imagenes/test.png"))
                .Should().NotThrowAsync();
        }

        #endregion
    }
}