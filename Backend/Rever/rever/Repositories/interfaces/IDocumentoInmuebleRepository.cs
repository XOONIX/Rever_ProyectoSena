using rever.Dtos;
using rever.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace rever.Repositories.Interfaces
{
    public interface IDocumentoInmuebleRepository
    {
        Task<DocumentoInmueble?> GetByIdAsync(int id_documento);
        Task<DocumentoInmueble?> GetExistentePorTipoAsync(int id_inmueble, int id_tipo_documento);
        Task<List<DocumentoInmuebleRespuestaDto>> GetPorInmuebleAsync(int id_inmueble);
        Task<List<DocumentoInmuebleRespuestaDto>> GetPendientesAsync();
        Task<bool> PostDocumentoAsync(DocumentoInmueble documento);
        Task<bool> PutDocumentoAsync(DocumentoInmueble documento);
        Task<bool> DeleteDocumentoAsync(DocumentoInmueble documento);
        Task<ResumenValidacionInmuebleDto> ObtenerResumenValidacionAsync(int id_inmueble);
        Task<bool> CumpleDocumentosObligatoriosAsync(int id_inmueble);
    }
}
