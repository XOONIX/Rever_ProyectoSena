using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using rever.Models;
using rever.Repositories;
using rever.Tests.Helpers;
using Xunit;

namespace rever.Tests.Repositories
{
    public class TipoDocumentoRepositoryTest
    {
        [Fact]
        public async Task CrudBasico_CreaActualizaYFiltraActivos()
        {
            using var context = RepositoryTestHelper.CreateInMemoryContext();
            var repository = new TipoDocumentoRepository(context);

            var obligatorio = new TipoDocumento { Nombre = "Certificado de Tradición", EsObligatorio = true, Activo = true };
            var opcional = new TipoDocumento { Nombre = "Paz y Salvo", EsObligatorio = false, Activo = false };

            await repository.PostTipoDocumentoAsync(obligatorio);
            await repository.PostTipoDocumentoAsync(opcional);

            var activos = await repository.GetTiposActivosAsync();
            activos.Should().ContainSingle(t => t.Nombre == "Certificado de Tradición");

            var todos = await repository.GetTodosAsync();
            todos.Should().HaveCount(2);

            obligatorio.Descripcion = "Actualizado";
            (await repository.PutTipoDocumentoAsync(obligatorio)).Should().BeTrue();
            var consultado = await repository.GetByIdAsync(obligatorio.IdTipoDocumento);
            consultado!.Descripcion.Should().Be("Actualizado");
        }

        [Fact]
        public async Task DeleteTipoDocumentoAsync_ConDocumentosAsociados_DesactivaEnVezDeEliminar()
        {
            using var context = RepositoryTestHelper.CreateInMemoryContext();
            var tipo = new TipoDocumento { IdTipoDocumento = 1, Nombre = "Escritura", EsObligatorio = true, Activo = true };
            context.TipoDocumento.Add(tipo);
            context.DocumentoInmueble.Add(new DocumentoInmueble
            {
                IdDocumento = 1,
                IdInmueble = 1,
                IdTipoDocumento = 1,
                UrlArchivo = "doc.pdf"
            });
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);

            var repository = new TipoDocumentoRepository(context);
            var ok = await repository.DeleteTipoDocumentoAsync(tipo);

            ok.Should().BeTrue();
            var enBd = await context.TipoDocumento.FirstAsync(t => t.IdTipoDocumento == 1, cancellationToken: TestContext.Current.CancellationToken);
            enBd.Activo.Should().BeFalse();
        }

        [Fact]
        public async Task DeleteTipoDocumentoAsync_SinDocumentosAsociados_EliminaFisicamente()
        {
            using var context = RepositoryTestHelper.CreateInMemoryContext();
            var tipo = new TipoDocumento { IdTipoDocumento = 2, Nombre = "Opcional Sin Uso", EsObligatorio = false, Activo = true };
            context.TipoDocumento.Add(tipo);
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);

            var repository = new TipoDocumentoRepository(context);
            var ok = await repository.DeleteTipoDocumentoAsync(tipo);

            ok.Should().BeTrue();
            (await context.TipoDocumento.AnyAsync(t => t.IdTipoDocumento == 2, cancellationToken: TestContext.Current.CancellationToken)).Should().BeFalse();
        }
    }
}
