using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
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
    public class FavoritoControllerTest
    {
        private readonly Mock<IFavoritoRepository> _favoritoRepoMock;
        private readonly Mock<IInmuebleRepository> _inmuebleRepoMock;
        private readonly FavoritoController _sut;

        public FavoritoControllerTest()
        {
            _favoritoRepoMock = new Mock<IFavoritoRepository>();
            _inmuebleRepoMock = new Mock<IInmuebleRepository>();
            _sut = new FavoritoController(_favoritoRepoMock.Object, _inmuebleRepoMock.Object);
            ControllerTestHelper.AsignarUsuario(_sut, ControllerTestHelper.CrearUsuario(15, "3"));
        }

        [Fact]
        public async Task ListarMisFavoritos_SinIdEnToken_RetornaUnauthorized()
        {
            ControllerTestHelper.AsignarUsuario(_sut, ControllerTestHelper.CrearUsuarioSinId("3"));

            var result = await _sut.ListarMisFavoritos();

            var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
            objectResult.StatusCode.Should().Be(401);
        }

        [Fact]
        public async Task ListarMisFavoritos_Valido_RetornaOk()
        {
            var lista = new List<InmuebleListadoDto> { new() { IdInmueble = 1, Titulo = "Casa", EsFavorito = true } };
            _favoritoRepoMock.Setup(r => r.GetFavoritosByUsuarioAsync(15)).ReturnsAsync(lista);

            var result = await _sut.ListarMisFavoritos();

            var ok = result.Should().BeOfType<OkObjectResult>().Subject;
            ok.Value.Should().BeEquivalentTo(lista);
        }

        [Fact]
        public async Task AgregarFavorito_InmuebleNoExisteOInactivo_RetornaNotFound()
        {
            _inmuebleRepoMock.Setup(r => r.GetInmuebleById(99)).ReturnsAsync((Inmueble?)null);

            var result = await _sut.AgregarFavorito(99);

            var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
            objectResult.StatusCode.Should().Be(404);
        }

        [Fact]
        public async Task AgregarFavorito_YaExiste_RetornaConflict409()
        {
            _inmuebleRepoMock.Setup(r => r.GetInmuebleById(5)).ReturnsAsync(ControllerTestHelper.CrearInmueble(2, 5));
            _favoritoRepoMock.Setup(r => r.ExisteFavoritoAsync(15, 5)).ReturnsAsync(true);

            var result = await _sut.AgregarFavorito(5);

            var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
            objectResult.StatusCode.Should().Be(409);
        }

        [Fact]
        public async Task AgregarFavorito_Valido_RetornaOk()
        {
            _inmuebleRepoMock.Setup(r => r.GetInmuebleById(5)).ReturnsAsync(ControllerTestHelper.CrearInmueble(2, 5));
            _favoritoRepoMock.Setup(r => r.ExisteFavoritoAsync(15, 5)).ReturnsAsync(false);
            _favoritoRepoMock.Setup(r => r.AgregarFavoritoAsync(15, 5)).ReturnsAsync(true);

            var result = await _sut.AgregarFavorito(5);

            var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
            objectResult.StatusCode.Should().Be(200);
        }

        [Fact]
        public async Task EliminarFavorito_NoExiste_RetornaNotFound()
        {
            _favoritoRepoMock.Setup(r => r.EliminarFavoritoAsync(15, 5)).ReturnsAsync(false);

            var result = await _sut.EliminarFavorito(5);

            var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
            objectResult.StatusCode.Should().Be(404);
        }

        [Fact]
        public async Task EliminarFavorito_Existe_RetornaOk()
        {
            _favoritoRepoMock.Setup(r => r.EliminarFavoritoAsync(15, 5)).ReturnsAsync(true);

            var result = await _sut.EliminarFavorito(5);

            var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
            objectResult.StatusCode.Should().Be(200);
        }

        [Fact]
        public async Task ContarFavoritos_Valido_RetornaOk()
        {
            _favoritoRepoMock.Setup(r => r.ContarFavoritosInmuebleAsync(5)).ReturnsAsync(4);

            var result = await _sut.ContarFavoritos(5);

            var ok = result.Should().BeOfType<OkObjectResult>().Subject;
            System.Text.Json.JsonSerializer.Serialize(ok.Value).Should().Contain("4");
        }
    }
}
