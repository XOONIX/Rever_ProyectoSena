using System.Threading.Tasks;
using FluentAssertions;
using rever.Models;
using rever.Repositories;
using rever.Tests.Helpers;
using Xunit;

namespace rever.Tests.Repositories
{
    public class DocumentoInmuebleRepositoryTest
    {
        [Fact]
        public async Task ObtenerResumenValidacionAsync_CalculaFaltantesPendientesYAprobados()
        {
            using var context = RepositoryTestHelper.CreateInMemoryContext();
            context.TipoDocumento.AddRange(
                new TipoDocumento { IdTipoDocumento = 1, Nombre = "Certificado", EsObligatorio = true, Activo = true },
                new TipoDocumento { IdTipoDocumento = 2, Nombre = "Cédula", EsObligatorio = true, Activo = true },
                new TipoDocumento { IdTipoDocumento = 3, Nombre = "Predial", EsObligatorio = false, Activo = true }
            );
            context.DocumentoInmueble.AddRange(
                new DocumentoInmueble
                {
                    IdDocumento = 10,
                    IdInmueble = 5,
                    IdTipoDocumento = 1,
                    UrlArchivo = "cert.pdf",
                    NombreOriginal = "certificado.pdf",
                    EstadoValidacion = "aprobado"
                },
                new DocumentoInmueble
                {
                    IdDocumento = 11,
                    IdInmueble = 5,
                    IdTipoDocumento = 2,
                    UrlArchivo = "cedula.png",
                    NombreOriginal = "cedula.png",
                    EstadoValidacion = "pendiente"
                }
            );
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);

            var repository = new DocumentoInmuebleRepository(context);

            var resumen = await repository.ObtenerResumenValidacionAsync(5);
            resumen.ListoParaAprobar.Should().BeFalse();
            resumen.TotalObligatorios.Should().Be(2);
            resumen.ObligatoriosAprobados.Should().Be(1);
            resumen.Pendientes.Should().Be(1);
            resumen.Rechazados.Should().Be(0);
            resumen.DocumentosSubidos.Should().HaveCount(2);
            resumen.TiposFaltantes.Should().ContainSingle(f => f.IdTipoDocumento == 3);

            (await repository.CumpleDocumentosObligatoriosAsync(5)).Should().BeFalse();

            var docCedula = await repository.GetExistentePorTipoAsync(5, 2);
            docCedula!.EstadoValidacion = "aprobado";
            await repository.PutDocumentoAsync(docCedula);

            (await repository.CumpleDocumentosObligatoriosAsync(5)).Should().BeTrue();
            var resumenFinal = await repository.ObtenerResumenValidacionAsync(5);
            resumenFinal.ListoParaAprobar.Should().BeTrue();
        }

        [Fact]
        public async Task GetPendientesAsync_RetornaSoloPendientes()
        {
            using var context = RepositoryTestHelper.CreateInMemoryContext();
            context.TipoDocumento.Add(new TipoDocumento { IdTipoDocumento = 1, Nombre = "Escritura", EsObligatorio = true, Activo = true });
            context.DocumentoInmueble.AddRange(
                new DocumentoInmueble { IdDocumento = 1, IdInmueble = 1, IdTipoDocumento = 1, UrlArchivo = "a.pdf", EstadoValidacion = "pendiente" },
                new DocumentoInmueble { IdDocumento = 2, IdInmueble = 2, IdTipoDocumento = 1, UrlArchivo = "b.pdf", EstadoValidacion = "aprobado" }
            );
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);

            var repository = new DocumentoInmuebleRepository(context);
            var pendientes = await repository.GetPendientesAsync();

            pendientes.Should().ContainSingle(p => p.IdDocumento == 1);
        }
    }
}
