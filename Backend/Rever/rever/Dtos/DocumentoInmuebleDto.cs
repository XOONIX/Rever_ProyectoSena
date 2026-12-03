using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace rever.Dtos
{
    public class DocumentoInmuebleRespuestaDto
    {
        public int IdDocumento { get; set; }
        public int IdInmueble { get; set; }
        public int IdTipoDocumento { get; set; }
        public string? NombreTipoDocumento { get; set; }
        public bool EsObligatorio { get; set; }
        public string? NombreOriginal { get; set; }
        public string EstadoValidacion { get; set; } = "pendiente";
        public string? Observacion { get; set; }
        public int? IdRevisor { get; set; }
        public string? NombreRevisor { get; set; }
        public DateTime FechaSubida { get; set; }
        public DateTime? FechaRevision { get; set; }
    }

    public class RevisarDocumentoDto
    {
        [Required(ErrorMessage = "El estado de validación es obligatorio.")]
        [StringLength(20)]
        public required string EstadoValidacion { get; set; }

        [StringLength(500, ErrorMessage = "La observación no puede superar los 500 caracteres.")]
        public string? Observacion { get; set; }
    }

    public class TipoDocumentoFaltanteDto
    {
        public int IdTipoDocumento { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public bool EsObligatorio { get; set; }
    }

    public class ResumenValidacionInmuebleDto
    {
        public int IdInmueble { get; set; }
        public bool ListoParaAprobar { get; set; }
        public int TotalObligatorios { get; set; }
        public int ObligatoriosAprobados { get; set; }
        public int Pendientes { get; set; }
        public int Rechazados { get; set; }
        public List<DocumentoInmuebleRespuestaDto> DocumentosSubidos { get; set; } = new();
        public List<TipoDocumentoFaltanteDto> TiposFaltantes { get; set; } = new();
    }
}
