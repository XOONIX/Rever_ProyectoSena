using System.ComponentModel.DataAnnotations;

namespace rever.Dtos
{
    public class ActualizarEstadoInmuebleDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "El id del estado no es válido.")]
        public int IdEstado { get; set; }

        [StringLength(500, ErrorMessage = "La observación de rechazo no puede superar los 500 caracteres.")]
        public string? ObservacionRechazo { get; set; }
    }
}
