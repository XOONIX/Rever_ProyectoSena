using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using rever.Models;
using rever.contexto;
using rever.Repositories.Interfaces;

namespace rever.Repositories
{
    public class TipoInmuebleRepository : ITipoInmuebleRepository
    {
        private readonly DatabaseService _context;

        public TipoInmuebleRepository(DatabaseService context)
        {
            this._context =context;
        }

        public async Task<List<TipoInmueble>> GetTipoInmueble()
        {
            var data = await _context.TipoInmueble.ToListAsync();
            return data;
        }

        public async Task<TipoInmueble?> GetTipoInmuebleById(int id)
        {
            var data = await _context.TipoInmueble.FirstOrDefaultAsync(x => x.IdTipo == id);
            return data;
        }

        public async Task<bool> PostTipoInmueble(TipoInmueble tipo_inmueble)
        {
            await _context.TipoInmueble.AddAsync(tipo_inmueble);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> PutTipoInmueble(TipoInmueble tipo_inmueble)
        {
            var exist = await _context.TipoInmueble.FirstOrDefaultAsync(x => x.IdTipo == tipo_inmueble.IdTipo);
            if (exist == null)
            {
                return false;
            }

            exist.Nombre = tipo_inmueble.Nombre;
            _context.TipoInmueble.Update(tipo_inmueble);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteTipoInmueble(TipoInmueble tipo_inmueble)
        {
            _context.TipoInmueble.Remove(tipo_inmueble);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
