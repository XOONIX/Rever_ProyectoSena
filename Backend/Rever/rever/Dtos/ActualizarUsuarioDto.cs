using System.ComponentModel.DataAnnotations;

namespace rever.Dtos
{
    public class ActualizarUsuarioDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "El ID del usuario no es válido.")]
        public int IdUsuario { get; set; }

        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(100, ErrorMessage = "El nombre no puede superar los 100 caracteres.")]
        public required string Nombre { get; set; }

        [Required(ErrorMessage = "El teléfono es obligatorio.")]
        [Phone(ErrorMessage = "El formato del teléfono no es válido.")]
        [StringLength(20, ErrorMessage = "El teléfono no puede superar los 20 caracteres.")]
        public required string Telefono { get; set; }

        [Range(1, 3, ErrorMessage = "El id del rol debe estar entre 1 y 3.")]
        public int? IdRol { get; set; }

        public string? NuevaContraseña { get; set; }

        [StringLength(500)]
        public string? FotoPerfilUrl { get; set; }
    }
}
