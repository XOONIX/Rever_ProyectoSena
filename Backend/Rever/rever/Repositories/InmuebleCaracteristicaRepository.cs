using Microsoft.EntityFrameworkCore;
using rever.Models;
using rever.contexto;
using rever.Repositories.Interfaces;
using System.Collections.Generic;
using System.Threading.Tasks;
using static System.Net.Mime.MediaTypeNames;

namespace rever.Repositories
{
    public class InmuebleCaracteristicaRepository : IInmuebleCaracteristicaRepository
    {
        private readonly DatabaseService _context;

        public InmuebleCaracteristicaRepository(DatabaseService context)
        {
            this._context =context;
        }

        public async Task<List<InmuebleCaracteristica>> GetInmuebleCaracteristica()
        {
            var data = await _context.InmuebleCaracteristica.ToListAsync();
            return data;
        }

        public async Task<InmuebleCaracteristica?> GetByIds(int id_inmueble, int id_caracteristica)
        {
            var data = await _context.InmuebleCaracteristica
                .FirstOrDefaultAsync(x => x.IdInmueble == id_inmueble && x.IdCaracteristica == id_caracteristica);
            return data;
        }

        public async Task<bool> PostInmuebleCaracteristica(InmuebleCaracteristica inmueble_caracteristica)
        {
            var exist = await _context.InmuebleCaracteristica
                .FirstOrDefaultAsync(x => x.IdInmueble == inmueble_caracteristica.IdInmueble
                                        && x.IdCaracteristica == inmueble_caracteristica.IdCaracteristica);

            if (exist != null)
            {
                return false;
            }

            await _context.InmuebleCaracteristica.AddAsync(inmueble_caracteristica);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteInmuebleCaracteristica(InmuebleCaracteristica inmueble_caracteristica)
        {
            _context.InmuebleCaracteristica.Remove(inmueble_caracteristica);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
