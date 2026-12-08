using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using rever.Dtos;
using rever.Models;
using rever.contexto;
using rever.Repositories.Interfaces;

namespace rever.Repositories
{
    public class ContactoRepository : IContactoRepository
    {
        private readonly DatabaseService _context;

        public ContactoRepository(DatabaseService context)
        {
            this._context = context;
        }

        public async Task<List<Contacto>> GetContacto()
        {
            var data = await _context.Contacto.ToListAsync();
            return data;
        }

        public async Task<Contacto?> GetContactoById(int id)
        {
            var data = await _context.Contacto.FirstOrDefaultAsync(x => x.IdContacto == id);
            return data;
        }

        public async Task<List<ContactoRespuestaDto>> GetContactosPorVendedorAsync(int id_vendedor)
        {
            return await _context.Contacto
                .Where(c => c.IdVendedor == id_vendedor)
                .Include(c => c.Comprador)
                .Include(c => c.Inmueble)
                .OrderByDescending(c => c.Fecha)
                .Select(c => new ContactoRespuestaDto
                {
                    IdContacto = c.IdContacto,
                    IdInmueble = c.IdInmueble,
                    TituloInmueble = c.Inmueble != null ? c.Inmueble.Titulo : null,
                    IdComprador = c.IdComprador,
                    NombreComprador = c.Comprador != null ? c.Comprador.Nombre : null,
                    CorreoComprador = c.Comprador != null ? c.Comprador.Correo : null,
                    TelefonoComprador = c.Comprador != null ? c.Comprador.Telefono : null,
                    IdVendedor = c.IdVendedor,
                    Mensaje = c.Mensaje,
                    Fecha = c.Fecha
                })
                .ToListAsync();
        }

        public async Task<bool> PostContacto(Contacto contacto)
        {
            await _context.Contacto.AddAsync(contacto);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> PutContacto(Contacto contacto)
        {
            var exist = await _context.Contacto.FirstOrDefaultAsync(x => x.IdContacto == contacto.IdContacto);
            if (exist == null)
            {
                return false;
            }

            exist.IdComprador = contacto.IdComprador;
            exist.IdVendedor = contacto.IdVendedor;
            exist.IdInmueble = contacto.IdInmueble;
            exist.Mensaje = contacto.Mensaje;
            exist.Fecha = contacto.Fecha;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteContacto(Contacto contacto)
        {
            _context.Contacto.Remove(contacto);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
