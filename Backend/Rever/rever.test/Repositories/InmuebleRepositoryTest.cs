using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using rever.Models;
using rever.Repositories;
using rever.Tests.Helpers;
using TuProyecto.DTOs;
using Xunit;

namespace rever.Tests.Repositories
{
    public class InmuebleRepositoryTest
    {
        private static Inmueble CrearInmueble(int idInmueble, int idUsuario = 1, int idLocalidad = 1)
        {
            return new Inmueble
            {
                IdInmueble = idInmueble,
                Titulo = $"Inmueble {idInmueble}",
                Descripcion = "Hermosa propiedad",
                Precio = 250000000m,
                IdTipo = 1,
                IdModo = 1,
                Direccion = "Carrera 15 # 100-20",
                IdLocalidad = idLocalidad,
                Habitaciones = 3,
                Baños = 2,
                MetrosCuadrados = 85,
                Estrato = 4,
                Pisos = 1,
                Latitud = 4.678m,
                Longitud = -74.055m,
                IdUsuario = idUsuario,
                IdEstado = 1
            };
        }

        [Fact]
        public async Task GetInmueble_ExistenInmuebles_RetornaLista()
        {
            // ARRANGE
            using var context = RepositoryTestHelper.CreateInMemoryContext();
            context.Inmueble.AddRange(
                CrearInmueble(1),
                CrearInmueble(2)
            );
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);

            var repository = new InmuebleRepository(context);

            // ACT
            var resultado = await repository.GetInmueble();

            // ASSERT
            resultado.Should().NotBeNull();
            resultado.Should().HaveCount(2);
        }

        [Fact]
        public async Task GetInmuebleById_Existe_RetornaInmueble()
        {
            // ARRANGE
            using var context = RepositoryTestHelper.CreateInMemoryContext();
            context.Inmueble.Add(CrearInmueble(10));
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);

            var repository = new InmuebleRepository(context);

            // ACT
            var resultado = await repository.GetInmuebleById(10);

            // ASSERT
            resultado.Should().NotBeNull();
            resultado!.Titulo.Should().Be("Inmueble 10");
        }

        [Fact]
        public async Task GetInmuebleById_NoExiste_RetornaNull()
        {
            // ARRANGE
            using var context = RepositoryTestHelper.CreateInMemoryContext();
            var repository = new InmuebleRepository(context);

            // ACT
            var resultado = await repository.GetInmuebleById(999);

            // ASSERT
            resultado.Should().BeNull();
        }

        [Fact]
        public async Task PostInmueble_GuardaExitosamente()
        {
            // ARRANGE
            using var context = RepositoryTestHelper.CreateInMemoryContext();
            var repository = new InmuebleRepository(context);
            var nuevo = CrearInmueble(5);

            // ACT
            var resultado = await repository.PostInmueble(nuevo);

            // ASSERT
            resultado.Should().BeTrue();
            var enBd = await context.Inmueble.FirstOrDefaultAsync(i => i.IdInmueble == 5, cancellationToken: TestContext.Current.CancellationToken);
            enBd.Should().NotBeNull();
            enBd!.Titulo.Should().Be("Inmueble 5");
        }

        [Fact]
        public async Task PutInmueble_Existe_ActualizaYRetornaTrue()
        {
            // ARRANGE
            using var context = RepositoryTestHelper.CreateInMemoryContext();
            var item = CrearInmueble(1);
            context.Inmueble.Add(item);
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);

            var repository = new InmuebleRepository(context);
            item.Titulo = "Título Editado";
            item.Precio = 300000000m;

            // ACT
            var resultado = await repository.PutInmueble(item);

            // ASSERT
            resultado.Should().BeTrue();
            var enBd = await context.Inmueble.FirstOrDefaultAsync(i => i.IdInmueble == 1, cancellationToken: TestContext.Current.CancellationToken);
            enBd!.Titulo.Should().Be("Título Editado");
            enBd.Precio.Should().Be(300000000m);
        }

        [Fact]
        public async Task PutInmueble_NoExiste_RetornaFalse()
        {
            // ARRANGE
            using var context = RepositoryTestHelper.CreateInMemoryContext();
            var repository = new InmuebleRepository(context);
            var inexistente = CrearInmueble(999);

            // ACT
            var resultado = await repository.PutInmueble(inexistente);

            // ASSERT
            resultado.Should().BeFalse();
        }

        [Fact]
        public async Task DeleteInmueble_Existe_EliminaYRetornaTrue()
        {
            // ARRANGE
            using var context = RepositoryTestHelper.CreateInMemoryContext();
            var item = CrearInmueble(1);
            context.Inmueble.Add(item);
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);

            var repository = new InmuebleRepository(context);

            // ACT
            var resultado = await repository.DeleteInmueble(item);

            // ASSERT
            resultado.Should().BeTrue();
            var enBd = await context.Inmueble.FirstOrDefaultAsync(i => i.IdInmueble == 1, cancellationToken: TestContext.Current.CancellationToken);
            enBd.Should().BeNull();
        }

        [Fact]
        public async Task GetListadoAsync_RetornaListadoProyectadoConRelaciones()
        {
            // ARRANGE
            using var context = RepositoryTestHelper.CreateInMemoryContext();
            var ciudad = new Ciudad { IdCiudad = 1, Nombre = "Medellín" };
            var localidad = new Localidad { IdLocalidad = 1, Nombre = "Poblado", IdCiudad = 1, Ciudad = ciudad };
            var tipo = new TipoInmueble { IdTipo = 1, Nombre = "Apartamento" };
            var modo = new ModoTransaccion { IdModo = 1, Nombre = "Venta" };
            var caracteristica = new Caracteristica { IdCaracteristica = 1, Nombre = "Piscina" };

            context.Ciudad.Add(ciudad);
            context.Localidad.Add(localidad);
            context.TipoInmueble.Add(tipo);
            context.ModoTransaccion.Add(modo);
            context.Caracteristica.Add(caracteristica);

            var inmueble = CrearInmueble(1, idLocalidad: 1);
            inmueble.IdEstado = 2; // Aprobado
            inmueble.Localidad = localidad;
            inmueble.TipoInmueble = tipo;
            inmueble.ModoTransaccion = modo;
            inmueble.Imagenes.Add(new Imagen { IdImagen = 1, Url = "http://img.jpg", Portada = true, IdInmueble = 1 });
            inmueble.InmuebleCaracteristicas.Add(new InmuebleCaracteristica { IdInmueble = 1, IdCaracteristica = 1, Caracteristica = caracteristica });

            var inmueblePendiente = CrearInmueble(2, idLocalidad: 1);
            inmueblePendiente.IdEstado = 1;
            inmueblePendiente.Localidad = localidad;
            inmueblePendiente.TipoInmueble = tipo;
            inmueblePendiente.ModoTransaccion = modo;

            var inmuebleRechazado = CrearInmueble(3, idLocalidad: 1);
            inmuebleRechazado.IdEstado = 3;
            inmuebleRechazado.Localidad = localidad;
            inmuebleRechazado.TipoInmueble = tipo;
            inmuebleRechazado.ModoTransaccion = modo;

            context.Inmueble.AddRange(inmueble, inmueblePendiente, inmuebleRechazado);
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);

            var repository = new InmuebleRepository(context);

            // ACT
            var listado = (await repository.GetListadoAsync()).ToList();

            // ASSERT
            listado.Should().ContainSingle();
            var primero = listado.First();
            primero.IdInmueble.Should().Be(1);
            primero.Ciudad.Should().Be("Medellín");
            primero.Localidad.Should().Be("Poblado");
            primero.Tipo.Should().Be("Apartamento");
            primero.Modo.Should().Be("venta");
            primero.ImagenUrl.Should().Be("http://img.jpg");
            primero.Direccion.Should().Be("Carrera 15 # 100-20");
            primero.Latitud.Should().Be(4.678m);
            primero.Longitud.Should().Be(-74.055m);
            primero.Caracteristicas.Should().Contain("Piscina");
        }

        [Fact]
        public async Task GetDetalleAsync_Existe_RetornaDetalleCompleto()
        {
            // ARRANGE
            using var context = RepositoryTestHelper.CreateInMemoryContext();
            var ciudad = new Ciudad { IdCiudad = 1, Nombre = "Bogotá" };
            var localidad = new Localidad { IdLocalidad = 1, Nombre = "Chapinero", IdCiudad = 1, Ciudad = ciudad };
            var tipo = new TipoInmueble { IdTipo = 1, Nombre = "Casa" };
            var modo = new ModoTransaccion { IdModo = 1, Nombre = "Arriendo" };
            var vendedor = new Usuario
            {
                IdUsuario = 5,
                Nombre = "Carlos Propietario",
                Correo = "carlos@rever.com",
                Contraseña = "pass",
                Telefono = "3101234567",
                IdRol = 1
            };

            context.Ciudad.Add(ciudad);
            context.Localidad.Add(localidad);
            context.TipoInmueble.Add(tipo);
            context.ModoTransaccion.Add(modo);
            context.Usuario.Add(vendedor);

            var inmueble = CrearInmueble(10, idUsuario: 5, idLocalidad: 1);
            inmueble.Localidad = localidad;
            inmueble.TipoInmueble = tipo;
            inmueble.ModoTransaccion = modo;
            inmueble.Usuario = vendedor;

            context.Inmueble.Add(inmueble);
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);

            var repository = new InmuebleRepository(context);

            // ACT
            var detalle = await repository.GetDetalleAsync(10);

            // ASSERT
            detalle.Should().NotBeNull();
            detalle!.IdInmueble.Should().Be(10);
            detalle.NombreVendedor.Should().Be("Carlos Propietario");
            detalle.CorreoVendedor.Should().Be("carlos@rever.com");
            detalle.Modo.Should().Be("arriendo");
        }

        [Fact]
        public async Task PostInmuebleCompleto_LocalidadNoExiste_LanzaArgumentException()
        {
            // ARRANGE
            using var context = RepositoryTestHelper.CreateInMemoryContext();
            var repository = new InmuebleRepository(context);
            var dto = new CrearInmuebleDto
            {
                Titulo = "Casa campestre",
                Descripcion = "Amplia",
                Direccion = "Km 5",
                IdLocalidad = 999 // Inexistente
            };

            // ACT
            var accion = async () => await repository.PostInmuebleCompleto(dto, id_usuario: 1);

            // ASSERT
            await accion.Should().ThrowAsync<ArgumentException>()
                .WithMessage("La localidad seleccionada no existe.");
        }

        [Fact]
        public async Task PostInmuebleCompleto_CaracteristicaNoExiste_LanzaArgumentException()
        {
            // ARRANGE
            using var context = RepositoryTestHelper.CreateInMemoryContext();
            context.Localidad.Add(new Localidad { IdLocalidad = 1, Nombre = "Centro", IdCiudad = 1 });
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);

            var repository = new InmuebleRepository(context);
            var dto = new CrearInmuebleDto
            {
                Titulo = "Apartamento",
                Descripcion = "Moderno",
                Direccion = "Calle 10",
                IdLocalidad = 1,
                CaracteristicasIds = new List<int> { 999 } // Inexistente
            };

            // ACT
            var accion = async () => await repository.PostInmuebleCompleto(dto, id_usuario: 1);

            // ASSERT
            await accion.Should().ThrowAsync<ArgumentException>()
                .WithMessage("Una o más características no existen.");
        }

        [Fact]
        public async Task PostInmuebleCompleto_DatosValidos_GuardaInmuebleConImagenesYCaracteristicas()
        {
            // ARRANGE
            using var context = RepositoryTestHelper.CreateInMemoryContext();
            context.Localidad.Add(new Localidad { IdLocalidad = 1, Nombre = "Centro", IdCiudad = 1 });
            context.Caracteristica.Add(new Caracteristica { IdCaracteristica = 1, Nombre = "Garaje" });
            context.Caracteristica.Add(new Caracteristica { IdCaracteristica = 2, Nombre = "Vigilancia" });
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);

            var repository = new InmuebleRepository(context);
            var dto = new CrearInmuebleDto
            {
                Titulo = "Penthouse de Lujo",
                Descripcion = "Vista panorámica",
                Precio = 800000000m,
                IdTipo = 1,
                IdModo = 1,
                Direccion = "Avenida Principal # 1",
                IdLocalidad = 1,
                Habitaciones = 4,
                Banos = 3,
                Pisos = 2,
                MetrosCuadrados = 180,
                Estrato = 6,
                CaracteristicasIds = new List<int> { 1, 2 },
                ImagenesUrls = new List<string> { "http://foto1.jpg", "http://foto2.jpg" }
            };

            // ACT
            var inmuebleCreado = await repository.PostInmuebleCompleto(dto, id_usuario: 10);

            // ASSERT
            inmuebleCreado.Should().NotBeNull();
            inmuebleCreado!.Titulo.Should().Be("Penthouse de Lujo");

            var inmuebleEnBd = await context.Inmueble
                .Include(i => i.Imagenes)
                .Include(i => i.InmuebleCaracteristicas)
                .FirstOrDefaultAsync(i => i.IdInmueble == inmuebleCreado.IdInmueble, cancellationToken: TestContext.Current.CancellationToken);

            inmuebleEnBd.Should().NotBeNull();
            inmuebleEnBd!.Imagenes.Should().HaveCount(2);
            inmuebleEnBd.Imagenes.First(img => img.Url == "http://foto1.jpg").Portada.Should().BeTrue();
            inmuebleEnBd.InmuebleCaracteristicas.Should().HaveCount(2);
        }

        [Fact]
        public async Task GetListadoAdminAsync_RetornaInmueblesConEstadoPropietarioEImagenes()
        {
            using var context = RepositoryTestHelper.CreateInMemoryContext();
            var ciudad = new Ciudad { IdCiudad = 1, Nombre = "Bogotá" };
            var localidad = new Localidad { IdLocalidad = 1, Nombre = "Chapinero", IdCiudad = 1, Ciudad = ciudad };
            var tipo = new TipoInmueble { IdTipo = 1, Nombre = "Apartamento" };
            var modo = new ModoTransaccion { IdModo = 1, Nombre = "Arriendo" };
            var estado = new EstadoPublicacion { IdEstado = 1, Nombre = "pendiente" };
            var usuario = new Usuario
            {
                IdUsuario = 5,
                Nombre = "Laura AdminTest",
                Correo = "laura@rever.com",
                Contraseña = "hash",
                Telefono = "3101112233",
                IdRol = 2
            };

            context.Ciudad.Add(ciudad);
            context.Localidad.Add(localidad);
            context.TipoInmueble.Add(tipo);
            context.ModoTransaccion.Add(modo);
            context.EstadoPublicacion.Add(estado);
            context.Usuario.Add(usuario);

            var inmueble = CrearInmueble(1, idUsuario: 5, idLocalidad: 1);
            inmueble.EstadoPublicacion = estado;
            inmueble.Localidad = localidad;
            inmueble.TipoInmueble = tipo;
            inmueble.ModoTransaccion = modo;
            inmueble.Usuario = usuario;
            inmueble.Imagenes.Add(new Imagen { IdImagen = 10, Url = "http://img1.jpg", Portada = true, IdInmueble = 1 });

            context.Inmueble.Add(inmueble);
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);

            var repository = new InmuebleRepository(context);
            var resultado = (await repository.GetListadoAdminAsync()).ToList();

            resultado.Should().ContainSingle();
            var item = resultado[0];
            item.IdEstado.Should().Be(1);
            item.Estado.Should().Be("pendiente");
            item.Propietario.Should().Be("Laura AdminTest");
            item.CorreoPropietario.Should().Be("laura@rever.com");
            item.Imagenes.Should().ContainSingle(img => img.IdImagen == 10 && img.Portada);
        }

        [Fact]
        public async Task ActualizarEstadoAsync_Valido_ActualizaEstadoYRetornaTrue()
        {
            using var context = RepositoryTestHelper.CreateInMemoryContext();
            context.EstadoPublicacion.AddRange(
                new EstadoPublicacion { IdEstado = 1, Nombre = "pendiente" },
                new EstadoPublicacion { IdEstado = 2, Nombre = "aprobado" }
            );
            context.Inmueble.Add(CrearInmueble(1));
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);

            var repository = new InmuebleRepository(context);
            var resultado = await repository.ActualizarEstadoAsync(1, 2);

            resultado.Should().BeTrue();
            var enBd = await context.Inmueble.FirstAsync(i => i.IdInmueble == 1, cancellationToken: TestContext.Current.CancellationToken);
            enBd.IdEstado.Should().Be(2);
        }

        [Fact]
        public async Task ActualizarEstadoAsync_InmuebleNoExiste_RetornaFalse()
        {
            using var context = RepositoryTestHelper.CreateInMemoryContext();
            context.EstadoPublicacion.Add(new EstadoPublicacion { IdEstado = 2, Nombre = "aprobado" });
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);

            var repository = new InmuebleRepository(context);
            var resultado = await repository.ActualizarEstadoAsync(999, 2);

            resultado.Should().BeFalse();
        }

        [Fact]
        public async Task ActualizarEstadoAsync_EstadoNoExiste_LanzaArgumentException()
        {
            using var context = RepositoryTestHelper.CreateInMemoryContext();
            context.Inmueble.Add(CrearInmueble(1));
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);

            var repository = new InmuebleRepository(context);
            var accion = async () => await repository.ActualizarEstadoAsync(1, 999);

            await accion.Should().ThrowAsync<ArgumentException>();
        }

        [Fact]
        public async Task DeleteInmueble_ConDependencias_EliminaCascadaYRetornaTrue()
        {
            using var context = RepositoryTestHelper.CreateInMemoryContext();
            var inmueble = CrearInmueble(1);
            context.Inmueble.Add(inmueble);
            context.Imagen.Add(new Imagen { IdImagen = 1, Url = "http://foto.jpg", IdInmueble = 1 });
            context.InmuebleCaracteristica.Add(new InmuebleCaracteristica { IdInmueble = 1, IdCaracteristica = 1 });
            context.Contacto.Add(new Contacto { IdContacto = 1, IdComprador = 2, IdVendedor = 1, IdInmueble = 1, Mensaje = "Hola" });
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);

            var repository = new InmuebleRepository(context);
            var resultado = await repository.DeleteInmueble(inmueble);

            resultado.Should().BeTrue();
            (await context.Inmueble.AnyAsync(i => i.IdInmueble == 1, cancellationToken: TestContext.Current.CancellationToken)).Should().BeFalse();
            (await context.Imagen.AnyAsync(i => i.IdInmueble == 1, cancellationToken: TestContext.Current.CancellationToken)).Should().BeFalse();
            (await context.InmuebleCaracteristica.AnyAsync(i => i.IdInmueble == 1, cancellationToken: TestContext.Current.CancellationToken)).Should().BeFalse();
            (await context.Contacto.AnyAsync(i => i.IdInmueble == 1, cancellationToken: TestContext.Current.CancellationToken)).Should().BeFalse();
        }

        [Fact]
        public async Task PostInmuebleCompleto_ConNuevasCaracteristicas_CreaNuevasYReutilizaExistentes()
        {
            using var context = RepositoryTestHelper.CreateInMemoryContext();
            context.Localidad.Add(new Localidad { IdLocalidad = 1, Nombre = "Centro", IdCiudad = 1 });
            context.Caracteristica.Add(new Caracteristica { IdCaracteristica = 1, Nombre = "Garaje" });
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);

            var repository = new InmuebleRepository(context);
            var dto = new CrearInmuebleDto
            {
                Titulo = "Casa Moderna",
                Descripcion = "Con paneles y jacuzzi",
                Precio = 500000000m,
                IdTipo = 1,
                IdModo = 1,
                Direccion = "Carrera 7 # 45-10",
                IdLocalidad = 1,
                Habitaciones = 3,
                Banos = 2,
                Pisos = 2,
                MetrosCuadrados = 150,
                Estrato = 4,
                CaracteristicasIds = new List<int> { 1 },
                NuevasCaracteristicas = new List<string> { "garaje", "jacuzzi privado", "Jacuzzi Privado" }
            };

            var creado = await repository.PostInmuebleCompleto(dto, id_usuario: 10);

            creado.Should().NotBeNull();
            var totalCaracteristicas = await context.Caracteristica.CountAsync(TestContext.Current.CancellationToken);
            totalCaracteristicas.Should().Be(2);

            var relaciones = await context.InmuebleCaracteristica
                .Include(ic => ic.Caracteristica)
                .Where(ic => ic.IdInmueble == creado!.IdInmueble)
                .ToListAsync(TestContext.Current.CancellationToken);

            relaciones.Should().HaveCount(2);
            relaciones.Select(r => r.Caracteristica!.Nombre).Should().Contain(new[] { "Garaje", "Jacuzzi privado" });
        }

        [Fact]
        public async Task PostInmuebleCompleto_UrlImagenMayorA500_LanzaArgumentException()
        {
            using var context = RepositoryTestHelper.CreateInMemoryContext();
            context.Localidad.Add(new Localidad { IdLocalidad = 1, Nombre = "Centro", IdCiudad = 1 });
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);

            var repository = new InmuebleRepository(context);
            var urlLarga = "https://ejemplo.com/" + new string('a', 495);
            var dto = new CrearInmuebleDto
            {
                Titulo = "Apartamento",
                Descripcion = "Prueba URL",
                Direccion = "Calle 10 # 5-15",
                IdLocalidad = 1,
                ImagenesUrls = new List<string> { urlLarga }
            };

            var accion = async () => await repository.PostInmuebleCompleto(dto, id_usuario: 1);

            await accion.Should().ThrowAsync<ArgumentException>()
                .WithMessage("Cada URL de imagen no puede superar los 500 caracteres.");
        }

        [Fact]
        public async Task ActualizarEstadoAsync_ConDocumentoObligatorioSinAprobar_LanzaArgumentException()
        {
            using var context = RepositoryTestHelper.CreateInMemoryContext();
            context.EstadoPublicacion.AddRange(
                new EstadoPublicacion { IdEstado = 1, Nombre = "pendiente" },
                new EstadoPublicacion { IdEstado = 2, Nombre = "aprobado" }
            );
            context.TipoDocumento.Add(new TipoDocumento
            {
                IdTipoDocumento = 1,
                Nombre = "Certificado de Tradición y Libertad",
                EsObligatorio = true,
                Activo = true
            });
            context.Inmueble.Add(CrearInmueble(1));
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);

            var repository = new InmuebleRepository(context);
            var accion = async () => await repository.ActualizarEstadoAsync(1, 2);

            await accion.Should().ThrowAsync<ArgumentException>()
                .WithMessage("No se puede aprobar el inmueble porque aún tiene documentos obligatorios pendientes o rechazados.");
        }

        [Fact]
        public async Task ActualizarEstadoConObservacionAsync_DocumentosObligatoriosAprobados_ApruebaYLimpiaObservacion()
        {
            using var context = RepositoryTestHelper.CreateInMemoryContext();
            context.EstadoPublicacion.AddRange(
                new EstadoPublicacion { IdEstado = 1, Nombre = "pendiente" },
                new EstadoPublicacion { IdEstado = 2, Nombre = "aprobado" },
                new EstadoPublicacion { IdEstado = 3, Nombre = "rechazado" }
            );
            context.TipoDocumento.Add(new TipoDocumento
            {
                IdTipoDocumento = 1,
                Nombre = "Escritura Pública",
                EsObligatorio = true,
                Activo = true
            });
            var inmueble = CrearInmueble(1);
            inmueble.ObservacionRechazo = "Faltaban documentos";
            context.Inmueble.Add(inmueble);
            context.DocumentoInmueble.Add(new DocumentoInmueble
            {
                IdDocumento = 10,
                IdInmueble = 1,
                IdTipoDocumento = 1,
                UrlArchivo = "escritura.pdf",
                EstadoValidacion = "aprobado"
            });
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);

            var repository = new InmuebleRepository(context);
            var resultado = await repository.ActualizarEstadoConObservacionAsync(1, 2, null);

            resultado.Should().BeTrue();
            var enBd = await context.Inmueble.FirstAsync(i => i.IdInmueble == 1, cancellationToken: TestContext.Current.CancellationToken);
            enBd.IdEstado.Should().Be(2);
            enBd.ObservacionRechazo.Should().BeNull();
        }

        [Fact]
        public async Task ActualizarEstadoConObservacionAsync_Rechazado_GuardaObservacionRechazo()
        {
            using var context = RepositoryTestHelper.CreateInMemoryContext();
            context.EstadoPublicacion.AddRange(
                new EstadoPublicacion { IdEstado = 1, Nombre = "pendiente" },
                new EstadoPublicacion { IdEstado = 3, Nombre = "rechazado" }
            );
            context.Inmueble.Add(CrearInmueble(1));
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);

            var repository = new InmuebleRepository(context);
            var resultado = await repository.ActualizarEstadoConObservacionAsync(1, 3, "Fotos no corresponden al inmueble");

            resultado.Should().BeTrue();
            var enBd = await context.Inmueble.FirstAsync(i => i.IdInmueble == 1, cancellationToken: TestContext.Current.CancellationToken);
            enBd.IdEstado.Should().Be(3);
            enBd.ObservacionRechazo.Should().Be("Fotos no corresponden al inmueble");
        }

        [Fact]
        public async Task GetListadoVendedorAsync_RetornaSoloInmueblesActivosDelVendedor()
        {
            using var context = RepositoryTestHelper.CreateInMemoryContext();
            var ciudad = new Ciudad { IdCiudad = 1, Nombre = "Bogotá" };
            var localidad = new Localidad { IdLocalidad = 1, Nombre = "Chapinero", IdCiudad = 1, Ciudad = ciudad };
            var tipo = new TipoInmueble { IdTipo = 1, Nombre = "Apartamento" };
            var modo = new ModoTransaccion { IdModo = 1, Nombre = "Venta" };
            var estado = new EstadoPublicacion { IdEstado = 1, Nombre = "pendiente" };
            var vendedor10 = new Usuario { IdUsuario = 10, Nombre = "V10", Correo = "v10@rever.com", Contraseña = "h", Telefono = "3001112233", IdRol = 2 };
            var vendedor20 = new Usuario { IdUsuario = 20, Nombre = "V20", Correo = "v20@rever.com", Contraseña = "h", Telefono = "3004445566", IdRol = 2 };

            context.Ciudad.Add(ciudad);
            context.Localidad.Add(localidad);
            context.TipoInmueble.Add(tipo);
            context.ModoTransaccion.Add(modo);
            context.EstadoPublicacion.Add(estado);
            context.Usuario.AddRange(vendedor10, vendedor20);

            var propioActivo = CrearInmueble(1, idUsuario: 10);
            var propioInactivo = CrearInmueble(2, idUsuario: 10);
            propioInactivo.Activo = false;
            var ajeno = CrearInmueble(3, idUsuario: 20);

            context.Inmueble.AddRange(propioActivo, propioInactivo, ajeno);
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);

            var repository = new InmuebleRepository(context);
            var resultado = (await repository.GetListadoVendedorAsync(10)).ToList();

            resultado.Should().ContainSingle(i => i.IdInmueble == 1);
        }
    }
}
