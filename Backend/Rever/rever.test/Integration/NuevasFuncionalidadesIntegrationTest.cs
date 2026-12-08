using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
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
    public class NuevasFuncionalidadesIntegrationTest : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly CustomWebApplicationFactory _factory;

        public NuevasFuncionalidadesIntegrationTest(CustomWebApplicationFactory factory)
        {
            _factory = factory;
        }

        private static MultipartFormDataContent CrearFormularioArchivo(string nombreArchivo, string contentType, byte[] contenido, int? idInmueble = null, int? idTipoDocumento = null)
        {
            var form = new MultipartFormDataContent();
            var fileContent = new ByteArrayContent(contenido);
            fileContent.Headers.ContentType = new MediaTypeHeaderValue(contentType);
            form.Add(fileContent, "archivo", nombreArchivo);

            if (idInmueble.HasValue)
            {
                form.Add(new StringContent(idInmueble.Value.ToString()), "idInmueble");
            }

            if (idTipoDocumento.HasValue)
            {
                form.Add(new StringContent(idTipoDocumento.Value.ToString()), "idTipoDocumento");
            }

            return form;
        }

        [Fact]
        public async Task FlujoFotoPerfil_SubirProtegerYEliminar()
        {
            await _factory.EjecutarEnContextoAsync(async context =>
            {
                if (!await context.Usuario.AnyAsync(u => u.IdUsuario == 501))
                {
                    context.Usuario.Add(new Usuario
                    {
                        IdUsuario = 501,
                        Nombre = "Usuario Perfil",
                        Correo = "perfil501@rever.com",
                        Contraseña = "hash",
                        Telefono = "3001112233",
                        IdRol = 3,
                        Confirmado = true
                    });
                }

                await context.SaveChangesAsync();
            });

            var clientePropio = _factory.CrearClienteAutenticado(idUsuario: 501, rol: "3", correo: "perfil501@rever.com");
            var clienteAjeno = _factory.CrearClienteAutenticado(idUsuario: 502, rol: "3", correo: "otro502@rever.com");

            // Un tercero no puede cambiar la foto de otro usuario
            using var formAjeno = CrearFormularioArchivo("avatar.png", "image/png", [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
            var respAjeno = await clienteAjeno.PostAsync("/api/Usuario/501/foto", formAjeno, TestContext.Current.CancellationToken);
            respAjeno.StatusCode.Should().Be(HttpStatusCode.Forbidden);

            // El dueño sube su foto y se guarda en carpeta imagenperfil
            using var formPropio = CrearFormularioArchivo("avatar.png", "image/png", [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
            var respSubida = await clientePropio.PostAsync("/api/Usuario/501/foto", formPropio, TestContext.Current.CancellationToken);
            respSubida.StatusCode.Should().Be(HttpStatusCode.OK);

            var jsonSubida = await respSubida.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: TestContext.Current.CancellationToken);
            var urlGenerada = jsonSubida.GetProperty("fotoPerfilUrl").GetString();
            urlGenerada.Should().Contain("imagenperfil/");

            // El usuario elimina su foto
            var respEliminar = await clientePropio.DeleteAsync("/api/Usuario/501/foto", TestContext.Current.CancellationToken);
            respEliminar.StatusCode.Should().Be(HttpStatusCode.OK);

            await _factory.EjecutarEnContextoAsync(async context =>
            {
                var u = await context.Usuario.FirstAsync(x => x.IdUsuario == 501);
                u.FotoPerfilUrl.Should().BeNull();
            });
        }

        [Fact]
        public async Task FlujoFavoritos_CompradorAgregaListaYElimina_VendedorNoAutorizado()
        {
            await _factory.EjecutarEnContextoAsync(async context =>
            {
                if (!await context.EstadoPublicacion.AnyAsync(e => e.IdEstado == 2))
                {
                    context.EstadoPublicacion.Add(new EstadoPublicacion { IdEstado = 2, Nombre = "aprobado" });
                }
                if (!await context.Ciudad.AnyAsync(c => c.IdCiudad == 600))
                {
                    context.Ciudad.Add(new Ciudad { IdCiudad = 600, Nombre = "Medellín" });
                }
                if (!await context.Localidad.AnyAsync(l => l.IdLocalidad == 600))
                {
                    context.Localidad.Add(new Localidad { IdLocalidad = 600, Nombre = "Poblado", IdCiudad = 600 });
                }
                if (!await context.TipoInmueble.AnyAsync(t => t.IdTipo == 600))
                {
                    context.TipoInmueble.Add(new TipoInmueble { IdTipo = 600, Nombre = "Apartamento" });
                }
                if (!await context.ModoTransaccion.AnyAsync(m => m.IdModo == 600))
                {
                    context.ModoTransaccion.Add(new ModoTransaccion { IdModo = 600, Nombre = "Venta" });
                }
                if (!await context.Usuario.AnyAsync(u => u.IdUsuario == 601))
                {
                    context.Usuario.Add(new Usuario
                    {
                        IdUsuario = 601,
                        Nombre = "Vendedor Medellín",
                        Correo = "vendedor601@rever.com",
                        Contraseña = "hash",
                        Telefono = "3112223344",
                        IdRol = 2,
                        Confirmado = true,
                        FotoPerfilUrl = "https://rever.test/imgrever/imagenperfil/vendedor601.png"
                    });
                }
                if (!await context.Inmueble.AnyAsync(i => i.IdInmueble == 600))
                {
                    context.Inmueble.Add(new Inmueble
                    {
                        IdInmueble = 600,
                        Titulo = "Apto Poblado",
                        Descripcion = "Excelente vista",
                        Precio = 480000000m,
                        IdTipo = 600,
                        IdModo = 600,
                        Direccion = "Calle 10 # 40-20",
                        IdLocalidad = 600,
                        Habitaciones = 3,
                        Baños = 2,
                        MetrosCuadrados = 110,
                        Estrato = 6,
                        Pisos = 1,
                        Latitud = 6.2m,
                        Longitud = -75.5m,
                        IdUsuario = 601,
                        IdEstado = 2,
                        Activo = true
                    });
                }

                await context.SaveChangesAsync();
            });

            var compradorClient = _factory.CrearClienteAutenticado(idUsuario: 602, rol: "3", correo: "comprador602@rever.com");
            var vendedorClient = _factory.CrearClienteAutenticado(idUsuario: 601, rol: "2", correo: "vendedor601@rever.com");

            // Un vendedor (rol 2) no tiene acceso a favoritos de compradores
            var vendedorPost = await vendedorClient.PostAsync("/api/Favorito/600", null, TestContext.Current.CancellationToken);
            vendedorPost.StatusCode.Should().Be(HttpStatusCode.Forbidden);

            // Comprador agrega favorito
            var postFav = await compradorClient.PostAsync("/api/Favorito/600", null, TestContext.Current.CancellationToken);
            postFav.StatusCode.Should().Be(HttpStatusCode.OK);

            // Repetir da 409 Conflict
            var postDuplicado = await compradorClient.PostAsync("/api/Favorito/600", null, TestContext.Current.CancellationToken);
            postDuplicado.StatusCode.Should().Be(HttpStatusCode.Conflict);

            // Listado de favoritos y detalle reflejan EsFavorito = true y FotoPerfilVendedor
            var misFavs = await compradorClient.GetFromJsonAsync<List<InmuebleListadoDto>>("/api/Favorito", TestContext.Current.CancellationToken);
            misFavs.Should().ContainSingle(i => i.IdInmueble == 600 && i.EsFavorito);

            var detalle = await compradorClient.GetFromJsonAsync<InmuebleDetalleDto>("/api/Inmueble/600/Detalle", TestContext.Current.CancellationToken);
            detalle.Should().NotBeNull();
            detalle!.EsFavorito.Should().BeTrue();
            detalle.TotalFavoritos.Should().Be(1);
            detalle.FotoPerfilVendedor.Should().Be("https://rever.test/imgrever/imagenperfil/vendedor601.png");

            // Comprador elimina favorito
            var delFav = await compradorClient.DeleteAsync("/api/Favorito/600", TestContext.Current.CancellationToken);
            delFav.StatusCode.Should().Be(HttpStatusCode.OK);

            var detalleDespues = await compradorClient.GetFromJsonAsync<InmuebleDetalleDto>("/api/Inmueble/600/Detalle", TestContext.Current.CancellationToken);
            detalleDespues!.EsFavorito.Should().BeFalse();
            detalleDespues.TotalFavoritos.Should().Be(0);
        }

        [Fact]
        public async Task FlujoValidacionDocumentos_SubirRechazarResubirAprobarYAprobarInmueble()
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
                if (!await context.Ciudad.AnyAsync(c => c.IdCiudad == 700))
                {
                    context.Ciudad.Add(new Ciudad { IdCiudad = 700, Nombre = "Bogotá" });
                }
                if (!await context.Localidad.AnyAsync(l => l.IdLocalidad == 700))
                {
                    context.Localidad.Add(new Localidad { IdLocalidad = 700, Nombre = "Chapinero", IdCiudad = 700 });
                }
                if (!await context.TipoInmueble.AnyAsync(t => t.IdTipo == 700))
                {
                    context.TipoInmueble.Add(new TipoInmueble { IdTipo = 700, Nombre = "Casa" });
                }
                if (!await context.ModoTransaccion.AnyAsync(m => m.IdModo == 700))
                {
                    context.ModoTransaccion.Add(new ModoTransaccion { IdModo = 700, Nombre = "Venta" });
                }
                if (!await context.Usuario.AnyAsync(u => u.IdUsuario == 701))
                {
                    context.Usuario.Add(new Usuario
                    {
                        IdUsuario = 701,
                        Nombre = "Vendedor Docs",
                        Correo = "vendedor701@rever.com",
                        Contraseña = "hash",
                        Telefono = "3150001122",
                        IdRol = 2,
                        Confirmado = true
                    });
                }

                await context.SaveChangesAsync();
            });

            var adminClient = _factory.CrearClienteAutenticado(idUsuario: 1, rol: "1", correo: "admin@rever.com");
            var vendedorClient = _factory.CrearClienteAutenticado(idUsuario: 701, rol: "2", correo: "vendedor701@rever.com");
            var otroVendedorClient = _factory.CrearClienteAutenticado(idUsuario: 702, rol: "2", correo: "otro702@rever.com");

            // 1. Admin crea un tipo de documento obligatorio
            var respTipo = await adminClient.PostAsJsonAsync("/api/TipoDocumento", new TipoDocumento
            {
                Nombre = "Certificado de Tradición Integración",
                Descripcion = "No mayor a 30 días",
                EsObligatorio = true,
                Activo = true
            }, TestContext.Current.CancellationToken);
            respTipo.StatusCode.Should().Be(HttpStatusCode.OK);
            var tipoCreado = await respTipo.Content.ReadFromJsonAsync<TipoDocumento>(cancellationToken: TestContext.Current.CancellationToken);
            int idTipoDoc = tipoCreado!.IdTipoDocumento;

            // 2. Vendedor crea inmueble
            var dtoInmueble = new CrearInmuebleDto
            {
                Titulo = "Casa Chapinero Alto",
                Descripcion = "Propiedad con validación documental",
                Precio = 750000000m,
                IdTipo = 700,
                IdModo = 700,
                Direccion = "Carrera 4 # 60-10",
                IdLocalidad = 700,
                Habitaciones = 4,
                Banos = 3,
                Pisos = 2,
                MetrosCuadrados = 180,
                Estrato = 5
            };
            var respCrear = await vendedorClient.PostAsJsonAsync("/api/Inmueble/completo", dtoInmueble, TestContext.Current.CancellationToken);
            respCrear.StatusCode.Should().Be(HttpStatusCode.Created);
            var jsonCrear = await respCrear.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: TestContext.Current.CancellationToken);
            int idInmueble = jsonCrear.GetProperty("idInmueble").GetInt32();

            // 3. Intentar aprobar inmueble sin documentos obligatorios debe fallar con 400
            var aprobarSinDocs = await adminClient.PatchAsJsonAsync(
                $"/api/Inmueble/{idInmueble}/estado",
                new ActualizarEstadoInmuebleDto { IdEstado = 2 },
                TestContext.Current.CancellationToken);
            aprobarSinDocs.StatusCode.Should().Be(HttpStatusCode.BadRequest);

            // 4. Vendedor sube el documento PDF
            using var formSubida = CrearFormularioArchivo("tradicion.pdf", "application/pdf", Encoding.UTF8.GetBytes("%PDF-1.4"), idInmueble, idTipoDoc);
            var respSubir = await vendedorClient.PostAsync("/api/DocumentoInmueble/subir", formSubida, TestContext.Current.CancellationToken);
            respSubir.StatusCode.Should().Be(HttpStatusCode.OK);
            var docSubido = await respSubir.Content.ReadFromJsonAsync<DocumentoInmuebleRespuestaDto>(cancellationToken: TestContext.Current.CancellationToken);
            int idDoc = docSubido!.IdDocumento;

            // 5. Otro vendedor NO puede descargar el documento privado (403)
            var descargaAjena = await otroVendedorClient.GetAsync($"/api/DocumentoInmueble/{idDoc}/descargar", TestContext.Current.CancellationToken);
            descargaAjena.StatusCode.Should().Be(HttpStatusCode.Forbidden);

            // 6. Admin intenta rechazar sin observación -> 400
            var rechazoSinObs = await adminClient.PatchAsJsonAsync(
                $"/api/DocumentoInmueble/{idDoc}/revisar",
                new RevisarDocumentoDto { EstadoValidacion = "rechazado", Observacion = "" },
                TestContext.Current.CancellationToken);
            rechazoSinObs.StatusCode.Should().Be(HttpStatusCode.BadRequest);

            // 7. Admin rechaza con observación -> 200
            var rechazoValido = await adminClient.PatchAsJsonAsync(
                $"/api/DocumentoInmueble/{idDoc}/revisar",
                new RevisarDocumentoDto { EstadoValidacion = "rechazado", Observacion = "Documento vencido" },
                TestContext.Current.CancellationToken);
            rechazoValido.StatusCode.Should().Be(HttpStatusCode.OK);

            // 8. Vendedor resube el documento corregido (reinicia a pendiente)
            using var formResubida = CrearFormularioArchivo("tradicion_nueva.pdf", "application/pdf", Encoding.UTF8.GetBytes("%PDF-1.4 nuevo"), idInmueble, idTipoDoc);
            var respResubir = await vendedorClient.PostAsync("/api/DocumentoInmueble/subir", formResubida, TestContext.Current.CancellationToken);
            respResubir.StatusCode.Should().Be(HttpStatusCode.OK);
            var docResubido = await respResubir.Content.ReadFromJsonAsync<DocumentoInmuebleRespuestaDto>(cancellationToken: TestContext.Current.CancellationToken);
            docResubido!.EstadoValidacion.Should().Be("pendiente");

            // 9. Admin aprueba el documento
            var aprobarDoc = await adminClient.PatchAsJsonAsync(
                $"/api/DocumentoInmueble/{idDoc}/revisar",
                new RevisarDocumentoDto { EstadoValidacion = "aprobado", Observacion = "Todo en orden" },
                TestContext.Current.CancellationToken);
            aprobarDoc.StatusCode.Should().Be(HttpStatusCode.OK);

            // 10. El dueño descarga el documento de forma segura (200)
            var descargaPropia = await vendedorClient.GetAsync($"/api/DocumentoInmueble/{idDoc}/descargar", TestContext.Current.CancellationToken);
            descargaPropia.StatusCode.Should().Be(HttpStatusCode.OK);

            // 11. Resumen marca ListoParaAprobar = true y ahora sí se puede aprobar el inmueble
            var resumen = await adminClient.GetFromJsonAsync<ResumenValidacionInmuebleDto>($"/api/DocumentoInmueble/inmueble/{idInmueble}", TestContext.Current.CancellationToken);
            resumen!.ListoParaAprobar.Should().BeTrue();

            var aprobarConDocs = await adminClient.PatchAsJsonAsync(
                $"/api/Inmueble/{idInmueble}/estado",
                new ActualizarEstadoInmuebleDto { IdEstado = 2 },
                TestContext.Current.CancellationToken);
            aprobarConDocs.StatusCode.Should().Be(HttpStatusCode.OK);

            // 12. Ahora aparece en el listado público
            var listadoPublico = await _factory.CreateClient().GetFromJsonAsync<List<InmuebleListadoDto>>("/api/Inmueble", TestContext.Current.CancellationToken);
            listadoPublico.Should().Contain(i => i.IdInmueble == idInmueble);
        }
    }
}
