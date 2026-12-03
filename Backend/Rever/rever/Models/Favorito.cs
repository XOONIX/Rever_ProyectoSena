using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace rever.Models
{
    [Table("favoritos")]
    public class Favorito
    {
        [Required]
        [Column("id_usuario")]
        public int IdUsuario { get; set; }

        [Required]
        [Column("id_inmueble")]
        public int IdInmueble { get; set; }

        [Column("fecha_agregado")]
        public DateTime FechaAgregado { get; set; } = DateTime.UtcNow;

        [ForeignKey("IdUsuario")]
        public Usuario? Usuario { get; set; }

        [ForeignKey("IdInmueble")]
        public Inmueble? Inmueble { get; set; }
    }
}
