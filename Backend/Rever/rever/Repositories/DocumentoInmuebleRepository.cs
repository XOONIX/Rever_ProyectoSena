using Microsoft.EntityFrameworkCore;
using rever.contexto;
using rever.Dtos;
using rever.Models;
using rever.Repositories.Interfaces;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace rever.Repositories
{
    public class DocumentoInmuebleRepository : IDocumentoInmuebleRepository
    {
        private readonly DatabaseService _context;

        public DocumentoInmuebleRepository(DatabaseService context)
        {
            _context = context;
        }

        public async Task<DocumentoInmueble?> GetByIdAsync(int id_documento)
        {
            return await _context.DocumentoInmueble
                .Include(d => d.TipoDocumento)
                .Include(d => d.Revisor)
                .Include(d => d.Inmueble).ThenInclude(i => i!.Usuario)
                .FirstOrDefaultAsync(d => d.IdDocumento == id_documento);
        }

        public async Task<DocumentoInmueble?> GetExistentePorTipoAsync(int id_inmueble, int id_tipo_documento)
        {
            return await _context.DocumentoInmueble
                .FirstOrDefaultAsync(d => d.IdInmueble == id_inmueble && d.IdTipoDocumento == id_tipo_documento);
        }

        public async Task<List<DocumentoInmuebleRespuestaDto>> GetPorInmuebleAsync(int id_inmueble)
        {
            return await _context.DocumentoInmueble
                .Where(d => d.IdInmueble == id_inmueble)
                .Include(d => d.TipoDocumento)
                .Include(d => d.Revisor)
                .OrderBy(d => d.IdTipoDocumento)
                .Select(d => new DocumentoInmuebleRespuestaDto
                {
                    IdDocumento = d.IdDocumento,
                    IdInmueble = d.IdInmueble,
                    IdTipoDocumento = d.IdTipoDocumento,
                    NombreTipoDocumento = d.TipoDocumento != null ? d.TipoDocumento.Nombre : null,
                    EsObligatorio = d.TipoDocumento != null && d.TipoDocumento.EsObligatorio,
                    NombreOriginal = d.NombreOriginal,
                    EstadoValidacion = d.EstadoValidacion,
                    Observacion = d.Observacion,
                    IdRevisor = d.IdRevisor,
                    NombreRevisor = d.Revisor != null ? d.Revisor.Nombre : null,
                    FechaSubida = d.FechaSubida,
                    FechaRevision = d.FechaRevision
                })
                .ToListAsync();
        }

        public async Task<List<DocumentoInmuebleRespuestaDto>> GetPendientesAsync()
        {
            return await _context.DocumentoInmueble
                .Where(d => d.EstadoValidacion == "pendiente")
                .Include(d => d.TipoDocumento)
                .Include(d => d.Revisor)
                .OrderBy(d => d.FechaSubida)
                .Select(d => new DocumentoInmuebleRespuestaDto
                {
                    IdDocumento = d.IdDocumento,
                    IdInmueble = d.IdInmueble,
                    IdTipoDocumento = d.IdTipoDocumento,
                    NombreTipoDocumento = d.TipoDocumento != null ? d.TipoDocumento.Nombre : null,
                    EsObligatorio = d.TipoDocumento != null && d.TipoDocumento.EsObligatorio,
                    NombreOriginal = d.NombreOriginal,
                    EstadoValidacion = d.EstadoValidacion,
                    Observacion = d.Observacion,
                    IdRevisor = d.IdRevisor,
                    NombreRevisor = d.Revisor != null ? d.Revisor.Nombre : null,
                    FechaSubida = d.FechaSubida,
                    FechaRevision = d.FechaRevision
                })
                .ToListAsync();
        }

        public async Task<bool> PostDocumentoAsync(DocumentoInmueble documento)
        {
            await _context.DocumentoInmueble.AddAsync(documento);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> PutDocumentoAsync(DocumentoInmueble documento)
        {
            var exist = await _context.DocumentoInmueble
                .FirstOrDefaultAsync(d => d.IdDocumento == documento.IdDocumento);
            if (exist == null)
            {
                return false;
            }

            exist.UrlArchivo = documento.UrlArchivo;
            exist.NombreOriginal = documento.NombreOriginal;
            exist.EstadoValidacion = documento.EstadoValidacion;
            exist.Observacion = documento.Observacion;
            exist.IdRevisor = documento.IdRevisor;
            exist.FechaSubida = documento.FechaSubida;
            exist.FechaRevision = documento.FechaRevision;

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteDocumentoAsync(DocumentoInmueble documento)
        {
            _context.DocumentoInmueble.Remove(documento);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<ResumenValidacionInmuebleDto> ObtenerResumenValidacionAsync(int id_inmueble)
        {
            var tipos_activos = await _context.TipoDocumento
                .Where(t => t.Activo)
                .OrderByDescending(t => t.EsObligatorio)
                .ThenBy(t => t.IdTipoDocumento)
                .ToListAsync();

            var documentos = await GetPorInmuebleAsync(id_inmueble);
            var ids_subidos = documentos.Select(d => d.IdTipoDocumento).ToHashSet();
            var ids_aprobados = documentos
                .Where(d => d.EstadoValidacion == "aprobado")
                .Select(d => d.IdTipoDocumento)
                .ToHashSet();

            var obligatorios = tipos_activos.Where(t => t.EsObligatorio).ToList();
            var obligatorios_aprobados = obligatorios.Count(t => ids_aprobados.Contains(t.IdTipoDocumento));

            var faltantes = tipos_activos
                .Where(t => !ids_subidos.Contains(t.IdTipoDocumento))
                .Select(t => new TipoDocumentoFaltanteDto
                {
                    IdTipoDocumento = t.IdTipoDocumento,
                    Nombre = t.Nombre,
                    Descripcion = t.Descripcion,
                    EsObligatorio = t.EsObligatorio
                })
                .ToList();

            return new ResumenValidacionInmuebleDto
            {
                IdInmueble = id_inmueble,
                ListoParaAprobar = obligatorios_aprobados == obligatorios.Count,
                TotalObligatorios = obligatorios.Count,
                ObligatoriosAprobados = obligatorios_aprobados,
                Pendientes = documentos.Count(d => d.EstadoValidacion == "pendiente"),
                Rechazados = documentos.Count(d => d.EstadoValidacion == "rechazado"),
                DocumentosSubidos = documentos,
                TiposFaltantes = faltantes
            };
        }

        public async Task<bool> CumpleDocumentosObligatoriosAsync(int id_inmueble)
        {
            var tipos_obligatorios = await _context.TipoDocumento
                .Where(t => t.Activo && t.EsObligatorio)
                .Select(t => t.IdTipoDocumento)
                .ToListAsync();

            if (tipos_obligatorios.Count == 0)
            {
                return true;
            }

            var aprobados = await _context.DocumentoInmueble
                .Where(d => d.IdInmueble == id_inmueble && d.EstadoValidacion == "aprobado")
                .Select(d => d.IdTipoDocumento)
                .Distinct()
                .ToListAsync();

            return tipos_obligatorios.All(id => aprobados.Contains(id));
        }
    }
}
