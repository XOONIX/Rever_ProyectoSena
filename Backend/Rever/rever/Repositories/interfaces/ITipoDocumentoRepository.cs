using rever.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace rever.Repositories.Interfaces
{
    public interface ITipoDocumentoRepository
    {
        Task<List<TipoDocumento>> GetTiposActivosAsync();
        Task<List<TipoDocumento>> GetTodosAsync();
        Task<TipoDocumento?> GetByIdAsync(int id);
        Task<bool> PostTipoDocumentoAsync(TipoDocumento tipo_documento);
        Task<bool> PutTipoDocumentoAsync(TipoDocumento tipo_documento);
        Task<bool> DeleteTipoDocumentoAsync(TipoDocumento tipo_documento);
    }
}
