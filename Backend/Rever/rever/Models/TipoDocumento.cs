using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace rever.Models
{
    [Table("tipos_documento")]
    public class TipoDocumento
    {
        [Key]
        [Column("id_tipo_documento")]
        public int IdTipoDocumento { get; set; }

        [Required(ErrorMessage = "El nombre del tipo de documento es obligatorio.")]
        [StringLength(100)]
        [Column("nombre")]
        public required string Nombre { get; set; }

        [StringLength(255)]
        [Column("descripcion")]
        public string? Descripcion { get; set; }

        [Column("es_obligatorio")]
        public bool EsObligatorio { get; set; } = true;

        [Column("activo")]
        public bool Activo { get; set; } = true;
    }
}
