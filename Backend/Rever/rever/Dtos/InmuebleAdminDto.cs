namespace rever.Dtos
{
    public class InmuebleImagenAdminDto
    {
        public int IdImagen { get; set; }
        public string Url { get; set; } = string.Empty;
        public bool Portada { get; set; }
    }

    public class InmuebleAdminDto
    {
        public int IdInmueble { get; set; }
        public string? Titulo { get; set; }
        public string? Descripcion { get; set; }
        public decimal Precio { get; set; }
        public string? Direccion { get; set; }
        public string? Ciudad { get; set; }
        public string? Localidad { get; set; }
        public string? Tipo { get; set; }
        public string? Modo { get; set; }
        public int Habitaciones { get; set; }
        public int Banos { get; set; }
        public int MetrosCuadrados { get; set; }
        public int Pisos { get; set; }
        public int Estrato { get; set; }
        public int IdEstado { get; set; }
        public string? Estado { get; set; }
        public DateTime FechaPublicacion { get; set; }
        public int IdUsuario { get; set; }
        public string? Propietario { get; set; }
        public string? CorreoPropietario { get; set; }
        public string? TelefonoPropietario { get; set; }
        public string? FotoPerfilPropietario { get; set; }
        public string? ImagenUrl { get; set; }
        public string? ObservacionRechazo { get; set; }
        public int DocumentosSubidos { get; set; }
        public int DocumentosAprobados { get; set; }
        public int DocumentosPendientes { get; set; }
        public List<InmuebleImagenAdminDto> Imagenes { get; set; } = new();
        public List<string> Caracteristicas { get; set; } = new();
    }
}
