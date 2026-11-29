using System.Collections.Generic;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using rever.Dtos;
using rever.Models;
using TuProyecto.DTOs;
using Xunit;

namespace rever.Tests.Integration
{
    public class InmuebleIntegrationTest : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly CustomWebApplicationFactory _factory;

        public InmuebleIntegrationTest(CustomWebApplicationFactory factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task ListarInmueble_SinAutenticacion_PermiteAcceso()
        {
            // ARRANGE
            var client = _factory.CreateClient();

            // ACT
            var response = await client.GetAsync("/api/Inmueble/listar", TestContext.Current.CancellationToken);

            // ASSERT: La ruta permite acceso anónimo
            response.StatusCode.Should().BeOneOf(HttpStatusCode.OK, HttpStatusCode.NotFound);
        }

        [Fact]
        public async Task CrearInmuebleCompleto_SinToken_Retorna401Unauthorized()
        {
            // ARRANGE: Cliente sin encabezado Authorization
            var client = _factory.CreateClient();
            var dto = new CrearInmuebleDto
            {
                Titulo = "Casa en venta",
                Descripcion = "Hermosa casa",
                Precio = 200000000m,
                IdTipo = 1,
                IdModo = 1,
                Direccion = "Calle 100 # 20-30",
                IdLocalidad = 1
            };

            // ACT
            var response = await client.PostAsJsonAsync("/api/Inmueble/completo", dto, cancellationToken: TestContext.Current.CancellationToken);

            // ASSERT
            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task FlujoCompleto_CrearInmuebleCompletoYConsultarDetalle()
        {
            // 1. Preparar dependencias en BD (Localidad, Ciudad, Característica)
            await _factory.EjecutarEnContextoAsync(async context =>
            {
                if (!await context.Ciudad.AnyAsync(c => c.IdCiudad == 100))
                {
                    context.Ciudad.Add(new Ciudad { IdCiudad = 100, Nombre = "Armenia" });
                }

                if (!await context.Localidad.AnyAsync(l => l.IdLocalidad == 100))
                {
                    context.Localidad.Add(new Localidad { IdLocalidad = 100, Nombre = "Norte", IdCiudad = 100 });
                }

                if (!await context.Caracteristica.AnyAsync(c => c.IdCaracteristica == 100))
                {
                    context.Caracteristica.Add(new Caracteristica { IdCaracteristica = 100, Nombre = "Zona BBQ" });
                }

                await context.SaveChangesAsync();
            });

            // 2. Cliente autenticado como Admin (Rol 1)
            var client = _factory.CrearClienteAutenticado(idUsuario: 25, rol: "1");

            var dto = new CrearInmuebleDto
            {
                Titulo = "Penthouse Quindío",
                Descripcion = "Con vista a la cordillera",
                Precio = 450000000m,
                IdTipo = 1,
                IdModo = 1,
                Direccion = "Avenida Bolívar # 10",
                IdLocalidad = 100,
                Habitaciones = 3,
                Banos = 3,
                Pisos = 2,
                MetrosCuadrados = 120,
                Estrato = 5,
                CaracteristicasIds = new List<int> { 100 },
                ImagenesUrls = new List<string> { "http://rever.com/foto1.jpg" }
            };

            // 3. POST /api/Inmueble/completo
            var postResponse = await client.PostAsJsonAsync("/api/Inmueble/completo", dto, cancellationToken: TestContext.Current.CancellationToken);
            postResponse.StatusCode.Should().Be(HttpStatusCode.Created);

            var postJson = await postResponse.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: TestContext.Current.CancellationToken);
            postJson.TryGetProperty("idInmueble", out var idProp).Should().BeTrue();
            int idInmuebleGenerado = idProp.GetInt32();
            idInmuebleGenerado.Should().BeGreaterThan(0);

            // 4. GET /api/Inmueble/{id}
            var getResponse = await client.GetAsync($"/api/Inmueble/{idInmuebleGenerado}", TestContext.Current.CancellationToken);
            getResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            var inmuebleConsultado = await getResponse.Content.ReadFromJsonAsync<Inmueble>(cancellationToken: TestContext.Current.CancellationToken);
            inmuebleConsultado.Should().NotBeNull();
            inmuebleConsultado!.Titulo.Should().Be("Penthouse Quindío");
        }

        [Fact]
        public async Task FlujoAdmin_ListarCambiarEstadoYEliminarInmuebleAjeno_YRechazarNoAdmin()
        {
            await _factory.EjecutarEnContextoAsync(async context =>
            {
                if (!await context.EstadoPublicacion.AnyAsync(e => e.IdEstado == 1))
                {
                    context.EstadoPublicacion.Add(new EstadoPublicacion { IdEstado = 1, Nombre = "pendiente" });
                }
                if (!await context.EstadoPublicacion.AnyAsync(e => e.IdEstado == 2))
                {
                    context.EstadoPublicacion.Add(new EstadoPublicacion { IdEstado = 2, Nombre = "aprobado" });
                }
                if (!await context.Ciudad.AnyAsync(c => c.IdCiudad == 200))
                {
                    context.Ciudad.Add(new Ciudad { IdCiudad = 200, Nombre = "Cali" });
                }
                if (!await context.Localidad.AnyAsync(l => l.IdLocalidad == 200))
                {
                    context.Localidad.Add(new Localidad { IdLocalidad = 200, Nombre = "Sur", IdCiudad = 200 });
                }
                if (!await context.TipoInmueble.AnyAsync(t => t.IdTipo == 200))
                {
                    context.TipoInmueble.Add(new TipoInmueble { IdTipo = 200, Nombre = "Casa" });
                }
                if (!await context.ModoTransaccion.AnyAsync(m => m.IdModo == 200))
                {
                    context.ModoTransaccion.Add(new ModoTransaccion { IdModo = 200, Nombre = "Venta" });
                }
                if (!await context.Usuario.AnyAsync(u => u.IdUsuario == 200))
                {
                    context.Usuario.Add(new Usuario
                    {
                        IdUsuario = 200,
                        Nombre = "Vendedor Cali",
                        Correo = "vendedor@rever.com",
                        Contraseña = "hash",
                        Telefono = "3100000000",
                        IdRol = 2,
                        Confirmado = true
                    });
                }

                await context.SaveChangesAsync();
            });

            var vendedorClient = _factory.CrearClienteAutenticado(idUsuario: 200, rol: "2", correo: "vendedor@rever.com");
            var adminClient = _factory.CrearClienteAutenticado(idUsuario: 1, rol: "1", correo: "admin@rever.com");

            // El vendedor crea un inmueble
            var dto = new CrearInmuebleDto
            {
                Titulo = "Casa Sur Cali",
                Descripcion = "Amplia casa para aprobar",
                Precio = 320000000m,
                IdTipo = 200,
                IdModo = 200,
                Direccion = "Calle 5 # 80-10",
                IdLocalidad = 200,
                Habitaciones = 3,
                Banos = 2,
                Pisos = 2,
                MetrosCuadrados = 140,
                Estrato = 4,
                NuevasCaracteristicas = new List<string> { "Paneles solares" },
                ImagenesUrls = new List<string> { "http://rever.com/casa-cali.jpg" }
            };

            var postResponse = await vendedorClient.PostAsJsonAsync("/api/Inmueble/completo", dto, cancellationToken: TestContext.Current.CancellationToken);
            postResponse.StatusCode.Should().Be(HttpStatusCode.Created);
            var postJson = await postResponse.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: TestContext.Current.CancellationToken);
            int idInmueble = postJson.GetProperty("idInmueble").GetInt32();

            var detalleDespuesCrear = await vendedorClient.GetFromJsonAsync<InmuebleDetalleDto>($"/api/Inmueble/{idInmueble}/Detalle", TestContext.Current.CancellationToken);
            detalleDespuesCrear.Should().NotBeNull();
            detalleDespuesCrear!.Caracteristicas.Should().Contain("Paneles solares");

            // Un vendedor (rol 2) no puede acceder a endpoints exclusivos de admin
            var listadoVendedor = await vendedorClient.GetAsync("/api/Inmueble/admin", TestContext.Current.CancellationToken);
            listadoVendedor.StatusCode.Should().Be(HttpStatusCode.Forbidden);

            var patchVendedor = await vendedorClient.PatchAsJsonAsync($"/api/Inmueble/{idInmueble}/estado", new ActualizarEstadoInmuebleDto { IdEstado = 2 }, cancellationToken: TestContext.Current.CancellationToken);
            patchVendedor.StatusCode.Should().Be(HttpStatusCode.Forbidden);

            // El admin (rol 1) lista, aprueba y elimina el inmueble del vendedor
            var listadoAdmin = await adminClient.GetAsync("/api/Inmueble/admin", TestContext.Current.CancellationToken);
            listadoAdmin.StatusCode.Should().Be(HttpStatusCode.OK);
            var inmueblesAdmin = await listadoAdmin.Content.ReadFromJsonAsync<List<InmuebleAdminDto>>(cancellationToken: TestContext.Current.CancellationToken);
            inmueblesAdmin.Should().NotBeNull();
            inmueblesAdmin.Should().Contain(i => i.IdInmueble == idInmueble && i.IdEstado == 1);

            // El inmueble recién creado (pendiente) NO debe aparecer en el listado público
            var listadoPublicoAntes = await _factory.CreateClient().GetFromJsonAsync<List<InmuebleListadoDto>>("/api/Inmueble", TestContext.Current.CancellationToken);
            listadoPublicoAntes.Should().NotContain(i => i.IdInmueble == idInmueble);

            var patchAdmin = await adminClient.PatchAsJsonAsync($"/api/Inmueble/{idInmueble}/estado", new ActualizarEstadoInmuebleDto { IdEstado = 2 }, cancellationToken: TestContext.Current.CancellationToken);
            patchAdmin.StatusCode.Should().Be(HttpStatusCode.OK);

            // Una vez aprobado, SÍ debe aparecer en el listado público
            var listadoPublicoDespues = await _factory.CreateClient().GetFromJsonAsync<List<InmuebleListadoDto>>("/api/Inmueble", TestContext.Current.CancellationToken);
            listadoPublicoDespues.Should().Contain(i => i.IdInmueble == idInmueble);

            var deleteAdmin = await adminClient.DeleteAsync($"/api/Inmueble/{idInmueble}", TestContext.Current.CancellationToken);
            deleteAdmin.StatusCode.Should().Be(HttpStatusCode.OK);
        }
    }
}
