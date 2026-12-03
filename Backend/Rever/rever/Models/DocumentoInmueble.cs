using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace rever.Models
{
    [Table("documentos_inmueble")]
    public class DocumentoInmueble
    {
        [Key]
        [Column("id_documento")]
        public int IdDocumento { get; set; }

        [Required(ErrorMessage = "El id del inmueble es obligatorio.")]
        [Column("id_inmueble")]
        public int IdInmueble { get; set; }

        [Required(ErrorMessage = "El id del tipo de documento es obligatorio.")]
        [Column("id_tipo_documento")]
        public int IdTipoDocumento { get; set; }

        [Required(ErrorMessage = "La ruta del archivo es obligatoria.")]
        [StringLength(500)]
        [Column("url_archivo")]
        public required string UrlArchivo { get; set; }

        [StringLength(150)]
        [Column("nombre_original")]
        public string? NombreOriginal { get; set; }

        [Required]
        [StringLength(20)]
        [Column("estado_validacion")]
        public string EstadoValidacion { get; set; } = "pendiente";

        [StringLength(500)]
        [Column("observacion")]
        public string? Observacion { get; set; }

        [Column("id_revisor")]
        public int? IdRevisor { get; set; }

        [Column("fecha_subida")]
        public DateTime FechaSubida { get; set; } = DateTime.UtcNow;

        [Column("fecha_revision")]
        public DateTime? FechaRevision { get; set; }

        [ForeignKey("IdInmueble")]
        public Inmueble? Inmueble { get; set; }

        [ForeignKey("IdTipoDocumento")]
        public TipoDocumento? TipoDocumento { get; set; }

        [ForeignKey("IdRevisor")]
        public Usuario? Revisor { get; set; }
    }
}
