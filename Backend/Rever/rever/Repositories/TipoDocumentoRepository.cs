using Microsoft.EntityFrameworkCore;
using rever.contexto;
using rever.Models;
using rever.Repositories.Interfaces;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace rever.Repositories
{
    public class TipoDocumentoRepository : ITipoDocumentoRepository
    {
        private readonly DatabaseService _context;

        public TipoDocumentoRepository(DatabaseService context)
        {
            _context = context;
        }

        public async Task<List<TipoDocumento>> GetTiposActivosAsync()
        {
            return await _context.TipoDocumento
                .Where(t => t.Activo)
                .OrderByDescending(t => t.EsObligatorio)
                .ThenBy(t => t.IdTipoDocumento)
                .ToListAsync();
        }

        public async Task<List<TipoDocumento>> GetTodosAsync()
        {
            return await _context.TipoDocumento
                .OrderByDescending(t => t.EsObligatorio)
                .ThenBy(t => t.IdTipoDocumento)
                .ToListAsync();
        }

        public async Task<TipoDocumento?> GetByIdAsync(int id)
        {
            return await _context.TipoDocumento.FirstOrDefaultAsync(t => t.IdTipoDocumento == id);
        }

        public async Task<bool> PostTipoDocumentoAsync(TipoDocumento tipo_documento)
        {
            await _context.TipoDocumento.AddAsync(tipo_documento);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> PutTipoDocumentoAsync(TipoDocumento tipo_documento)
        {
            var exist = await _context.TipoDocumento
                .FirstOrDefaultAsync(t => t.IdTipoDocumento == tipo_documento.IdTipoDocumento);
            if (exist == null)
            {
                return false;
            }

            exist.Nombre = tipo_documento.Nombre;
            exist.Descripcion = tipo_documento.Descripcion;
            exist.EsObligatorio = tipo_documento.EsObligatorio;
            exist.Activo = tipo_documento.Activo;

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteTipoDocumentoAsync(TipoDocumento tipo_documento)
        {
            var tiene_documentos = await _context.DocumentoInmueble
                .AnyAsync(d => d.IdTipoDocumento == tipo_documento.IdTipoDocumento);

            if (tiene_documentos)
            {
                tipo_documento.Activo = false;
                _context.TipoDocumento.Update(tipo_documento);
            }
            else
            {
                _context.TipoDocumento.Remove(tipo_documento);
            }

            await _context.SaveChangesAsync();
            return true;
        }
    }
}
