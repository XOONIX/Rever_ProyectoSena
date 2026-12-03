using rever.Dtos;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace rever.Repositories.Interfaces
{
    public interface IFavoritoRepository
    {
        Task<List<InmuebleListadoDto>> GetFavoritosByUsuarioAsync(int id_usuario);
        Task<HashSet<int>> GetIdsInmueblesFavoritosAsync(int id_usuario);
        Task<bool> ExisteFavoritoAsync(int id_usuario, int id_inmueble);
        Task<bool> AgregarFavoritoAsync(int id_usuario, int id_inmueble);
        Task<bool> EliminarFavoritoAsync(int id_usuario, int id_inmueble);
        Task<int> ContarFavoritosInmuebleAsync(int id_inmueble);
    }
}
