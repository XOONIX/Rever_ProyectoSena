using System.Collections.Generic;
using System.Threading.Tasks;
using rever.Models;

namespace rever.Repositories.Interfaces
{
    public interface IInmuebleCaracteristicaRepository
    {
        Task<List<InmuebleCaracteristica>> GetInmuebleCaracteristica();
        Task<InmuebleCaracteristica?> GetByIds(int id_inmueble, int id_caracteristica);
        Task<bool> PostInmuebleCaracteristica(InmuebleCaracteristica inmueble_caracteristica);
        Task<bool> DeleteInmuebleCaracteristica(InmuebleCaracteristica inmueble_caracteristica);
    }
}
