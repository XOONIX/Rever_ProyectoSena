using rever.Dtos;
using rever.Models;
using System.Collections.Generic;
using System.Threading.Tasks;
using TuProyecto.DTOs;

namespace rever.Repositories.Interfaces
{
    public interface IInmuebleRepository
    {
        Task<List<Inmueble>> GetInmueble();
        Task<Inmueble?> GetInmuebleById(int id);
        Task<bool> PostInmueble(Inmueble inmueble);
        Task<bool> PutInmueble(Inmueble inmueble);
        Task<bool> DeleteInmueble(Inmueble inmueble);
        Task<IEnumerable<InmuebleListadoDto>> GetListadoAsync();
        Task<IEnumerable<InmuebleAdminDto>> GetListadoAdminAsync();
        Task<InmuebleDetalleDto?> GetDetalleAsync(int id);
        Task<Inmueble?> PostInmuebleCompleto(CrearInmuebleDto dto, int idUsuario);
        Task<bool> ActualizarEstadoAsync(int idInmueble, int idEstado);
    }
}