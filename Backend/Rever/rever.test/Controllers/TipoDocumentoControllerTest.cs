using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using rever.Controllers;
using rever.Models;
using rever.Repositories.Interfaces;
using rever.Tests.Helpers;
using Xunit;

namespace rever.Tests.Controllers
{
    public class TipoDocumentoControllerTest
    {
        private readonly Mock<ITipoDocumentoRepository> _repoMock;
        private readonly TipoDocumentoController _sut;

        public TipoDocumentoControllerTest()
        {
            _repoMock = new Mock<ITipoDocumentoRepository>();
            _sut = new TipoDocumentoController(_repoMock.Object);
            ControllerTestHelper.AsignarUsuario(_sut, ControllerTestHelper.CrearUsuario(1, ControllerTestHelper.RolAdmin));
        }

        [Fact]
        public async Task ListarTiposActivos_RetornaOk()
        {
            var lista = new List<TipoDocumento> { new() { IdTipoDocumento = 1, Nombre = "Escritura", Activo = true } };
            _repoMock.Setup(r => r.GetTiposActivosAsync()).ReturnsAsync(lista);

            var result = await _sut.ListarTiposActivos();

            var ok = result.Should().BeOfType<OkObjectResult>().Subject;
            ok.Value.Should().BeEquivalentTo(lista);
        }

        [Fact]
        public async Task ObtenerTipoDocumento_NoExiste_RetornaNotFound()
        {
            _repoMock.Setup(r => r.GetByIdAsync(88)).ReturnsAsync((TipoDocumento?)null);

            var result = await _sut.ObtenerTipoDocumento(88);

            var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
            objectResult.StatusCode.Should().Be(404);
        }

        [Fact]
        public async Task CrearTipoDocumento_Valido_RetornaOk()
        {
            var tipo = new TipoDocumento { Nombre = "  Certificado  ", EsObligatorio = true };
            _repoMock.Setup(r => r.PostTipoDocumentoAsync(It.IsAny<TipoDocumento>())).ReturnsAsync(true);

            var result = await _sut.CrearTipoDocumento(tipo);

            var ok = result.Should().BeOfType<OkObjectResult>().Subject;
            tipo.Nombre.Should().Be("Certificado");
            ok.Value.Should().Be(tipo);
        }

        [Fact]
        public async Task EliminarTipoDocumento_Existe_RetornaOk()
        {
            var tipo = new TipoDocumento { IdTipoDocumento = 1, Nombre = "Escritura" };
            _repoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(tipo);
            _repoMock.Setup(r => r.DeleteTipoDocumentoAsync(tipo)).ReturnsAsync(true);

            var result = await _sut.EliminarTipoDocumento(1);

            var ok = result.Should().BeOfType<OkObjectResult>().Subject;
            ok.Value.Should().Be(true);
        }
    }
}
