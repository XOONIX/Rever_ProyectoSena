using System;
using System.Threading.Tasks;
using FluentAssertions;
using rever.Models;
using rever.Repositories;
using rever.Tests.Helpers;
using Xunit;

namespace rever.Tests.Repositories
{
    public class FavoritoRepositoryTest
    {
        private static Inmueble CrearInmueble(int id, bool activo = true)
        {
            return new Inmueble
            {
                IdInmueble = id,
                Titulo = $"Inmueble {id}",
                Descripcion = "Descripción",
                Precio = 300000000m,
                IdTipo = 1,
                IdModo = 1,
                Direccion = "Calle 10 # 20-30",
                IdLocalidad = 1,
                Habitaciones = 3,
                Baños = 2,
                MetrosCuadrados = 90,
                Estrato = 4,
                Pisos = 1,
                Latitud = 4.6m,
                Longitud = -74.0m,
                IdUsuario = 2,
                IdEstado = 2,
                Activo = activo
            };
        }

        [Fact]
        public async Task AgregarYConsultarFavoritos_FlujoCompleto_FuncionaCorrectamente()
        {
            using var context = RepositoryTestHelper.CreateInMemoryContext();
            var ciudad = new Ciudad { IdCiudad = 1, Nombre = "Bogotá" };
            var localidad = new Localidad { IdLocalidad = 1, Nombre = "Usaquén", IdCiudad = 1, Ciudad = ciudad };
            var tipo = new TipoInmueble { IdTipo = 1, Nombre = "Casa" };
            var modo = new ModoTransaccion { IdModo = 1, Nombre = "Venta" };

            context.Ciudad.Add(ciudad);
            context.Localidad.Add(localidad);
            context.TipoInmueble.Add(tipo);
            context.ModoTransaccion.Add(modo);
            context.Inmueble.AddRange(CrearInmueble(10), CrearInmueble(20, activo: false));
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);

            var repository = new FavoritoRepository(context);

            var agregado1 = await repository.AgregarFavoritoAsync(5, 10);
            var agregadoDuplicado = await repository.AgregarFavoritoAsync(5, 10);
            var agregadoInactivo = await repository.AgregarFavoritoAsync(5, 20);

            agregado1.Should().BeTrue();
            agregadoDuplicado.Should().BeFalse();
            agregadoInactivo.Should().BeTrue();

            (await repository.ExisteFavoritoAsync(5, 10)).Should().BeTrue();
            (await repository.ContarFavoritosInmuebleAsync(10)).Should().Be(1);

            var ids = await repository.GetIdsInmueblesFavoritosAsync(5);
            ids.Should().Contain(new[] { 10, 20 });

            // GetFavoritosByUsuarioAsync solo devuelve inmuebles activos
            var listado = await repository.GetFavoritosByUsuarioAsync(5);
            listado.Should().ContainSingle(i => i.IdInmueble == 10 && i.EsFavorito);

            var eliminado = await repository.EliminarFavoritoAsync(5, 10);
            eliminado.Should().BeTrue();
            (await repository.ExisteFavoritoAsync(5, 10)).Should().BeFalse();
            (await repository.EliminarFavoritoAsync(5, 10)).Should().BeFalse();
        }
    }
}
