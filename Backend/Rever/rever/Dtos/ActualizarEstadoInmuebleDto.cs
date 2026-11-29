using System.ComponentModel.DataAnnotations;

namespace rever.Dtos
{
    public class ActualizarEstadoInmuebleDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "El id del estado no es válido.")]
        public int IdEstado { get; set; }
    }
}
