using Microsoft.EntityFrameworkCore;
using rever.contexto;
using rever.Dtos;
using rever.Models;
using rever.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace rever.Repositories
{
    public class FavoritoRepository : IFavoritoRepository
    {
        private readonly DatabaseService _context;

        public FavoritoRepository(DatabaseService context)
        {
            _context = context;
        }

        public async Task<List<InmuebleListadoDto>> GetFavoritosByUsuarioAsync(int id_usuario)
        {
            return await _context.Favorito
                .Where(f => f.IdUsuario == id_usuario && f.Inmueble != null && f.Inmueble.Activo)
                .Include(f => f.Inmueble!).ThenInclude(i => i.Localidad).ThenInclude(l => l!.Ciudad)
                .Include(f => f.Inmueble!).ThenInclude(i => i.TipoInmueble)
                .Include(f => f.Inmueble!).ThenInclude(i => i.ModoTransaccion)
                .Include(f => f.Inmueble!).ThenInclude(i => i.Imagenes)
                .Include(f => f.Inmueble!).ThenInclude(i => i.InmuebleCaracteristicas).ThenInclude(ic => ic.Caracteristica)
                .OrderByDescending(f => f.FechaAgregado)
                .Select(f => new InmuebleListadoDto
                {
                    IdInmueble = f.Inmueble!.IdInmueble,
                    Titulo = f.Inmueble.Titulo,
                    Precio = f.Inmueble.Precio,
                    Ubicacion = f.Inmueble.Localidad!.Nombre + ", " + f.Inmueble.Localidad.Ciudad!.Nombre,
                    Habitaciones = f.Inmueble.Habitaciones,
                    Banos = f.Inmueble.Baños,
                    MetrosCuadrados = f.Inmueble.MetrosCuadrados,
                    Pisos = f.Inmueble.Pisos,
                    Tipo = f.Inmueble.TipoInmueble!.Nombre,
                    Modo = f.Inmueble.ModoTransaccion!.Nombre.ToLower(),
                    Ciudad = f.Inmueble.Localidad!.Ciudad!.Nombre,
                    Localidad = f.Inmueble.Localidad!.Nombre,
                    ImagenUrl = f.Inmueble.Imagenes.Where(img => img.Portada).Select(img => img.Url).FirstOrDefault()
                                ?? f.Inmueble.Imagenes.Select(img => img.Url).FirstOrDefault(),
                    Direccion = f.Inmueble.Direccion,
                    Latitud = f.Inmueble.Latitud,
                    Longitud = f.Inmueble.Longitud,
                    Caracteristicas = f.Inmueble.InmuebleCaracteristicas.Select(ic => ic.Caracteristica!.Nombre).ToList(),
                    EsFavorito = true
                })
                .ToListAsync();
        }

        public async Task<HashSet<int>> GetIdsInmueblesFavoritosAsync(int id_usuario)
        {
            var ids = await _context.Favorito
                .Where(f => f.IdUsuario == id_usuario)
                .Select(f => f.IdInmueble)
                .ToListAsync();

            return ids.ToHashSet();
        }

        public async Task<bool> ExisteFavoritoAsync(int id_usuario, int id_inmueble)
        {
            return await _context.Favorito
                .AnyAsync(f => f.IdUsuario == id_usuario && f.IdInmueble == id_inmueble);
        }

        public async Task<bool> AgregarFavoritoAsync(int id_usuario, int id_inmueble)
        {
            var existe = await ExisteFavoritoAsync(id_usuario, id_inmueble);
            if (existe)
            {
                return false;
            }

            var favorito = new Favorito
            {
                IdUsuario = id_usuario,
                IdInmueble = id_inmueble,
                FechaAgregado = DateTime.UtcNow
            };

            await _context.Favorito.AddAsync(favorito);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> EliminarFavoritoAsync(int id_usuario, int id_inmueble)
        {
            var exist = await _context.Favorito
                .FirstOrDefaultAsync(f => f.IdUsuario == id_usuario && f.IdInmueble == id_inmueble);
            if (exist == null)
            {
                return false;
            }

            _context.Favorito.Remove(exist);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<int> ContarFavoritosInmuebleAsync(int id_inmueble)
        {
            return await _context.Favorito.CountAsync(f => f.IdInmueble == id_inmueble);
        }
    }
}
