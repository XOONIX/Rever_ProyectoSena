using System;

namespace rever.Dtos
{
    public class ContactoRespuestaDto
    {
        public int IdContacto { get; set; }
        public int IdInmueble { get; set; }
        public string? TituloInmueble { get; set; }
        public int IdComprador { get; set; }
        public string? NombreComprador { get; set; }
        public string? CorreoComprador { get; set; }
        public string? TelefonoComprador { get; set; }
        public int IdVendedor { get; set; }
        public string Mensaje { get; set; } = string.Empty;
        public DateTime Fecha { get; set; }
    }
}
