using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using rever.Models;
using rever.contexto;
using rever.Repositories.Interfaces;

namespace rever.Repositories
{
    public class EstadoPublicacionRepository : IEstadoPublicacionRepository
    {
        private readonly DatabaseService _context;

        public EstadoPublicacionRepository(DatabaseService context)
        {
            this._context =context;
        }

        public async Task<List<EstadoPublicacion>> GetEstadoPublicacion()
        {
            var data = await _context.EstadoPublicacion.ToListAsync();
            return data;
        }

        public async Task<EstadoPublicacion?> GetEstadoPublicacionById(int id)
        {
            var data = await _context.EstadoPublicacion.FirstOrDefaultAsync(x => x.IdEstado == id);
            return data;
        }

        public async Task<bool> PostEstadoPublicacion(EstadoPublicacion estado_publicacion)
        {
            await _context.EstadoPublicacion.AddAsync(estado_publicacion);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> PutEstadoPublicacion(EstadoPublicacion estado_publicacion)
        {
            var exist = await _context.EstadoPublicacion.FirstOrDefaultAsync(x => x.IdEstado == estado_publicacion.IdEstado);
            if (exist == null)
            {
                return false;
            }

            exist.Nombre = estado_publicacion.Nombre;
            _context.EstadoPublicacion.Update(estado_publicacion);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteEstadoPublicacion(EstadoPublicacion estado_publicacion)
        {
            _context.EstadoPublicacion.Remove(estado_publicacion);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}