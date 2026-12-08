using Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using rever.Models;
using rever.Repositories.Interfaces;
using System;
using System.Net;
using System.Threading.Tasks;

namespace rever.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "1,2,3")]
    public class ContactoController : ControllerBase
    {
        private readonly IContactoRepository _contacto_repository;
        private readonly IUsuarioRepository? _usuario_repository;
        private readonly IInmuebleRepository? _inmueble_repository;
        private readonly IEmailService? _email_service;

        public ContactoController(
            IContactoRepository repository,
            IUsuarioRepository? usuario_repository = null,
            IInmuebleRepository? inmueble_repository = null,
            IEmailService? email_service = null)
        {
            _contacto_repository = repository;
            _usuario_repository = usuario_repository;
            _inmueble_repository = inmueble_repository;
            _email_service = email_service;
        }

        [HttpGet]
        [Authorize(Roles = "1")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ListarContacto()
        {
            try
            {
                if (User.Identity == null || !User.Identity.IsAuthenticated)
                {
                    return StatusCode(401, "401: Usuario no autenticado.");
                }

                var response = await _contacto_repository.GetContacto();
                if (response == null)
                {
                    return StatusCode(404, "404: No se encontraron contactos registrados.");
                }
                return StatusCode(200, response);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"500 Error Interno: {ex.Message}");
            }
        }

        [HttpGet("recibidos")]
        [Authorize(Roles = "1,2")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ListarRecibidos()
        {
            try
            {
                var id_usuario_token = User.ObtenerIdUsuario();
                if (!id_usuario_token.HasValue)
                {
                    return StatusCode(401, "401: No se pudo verificar la identidad desde el token.");
                }

                var contactos = await _contacto_repository.GetContactosPorVendedorAsync(id_usuario_token.Value);
                return Ok(contactos);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"500 Error Interno: {ex.Message}");
            }
        }

        [HttpGet("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ObtenerContacto(int id)
        {
            try
            {
                if (id <= 0)
                {
                    return StatusCode(400, "400: El ID proporcionado no es válido.");
                }

                var response = await _contacto_repository.GetContactoById(id);
                if (response == null)
                {
                    return StatusCode(404, $"404: No se encontró un contacto con ID {id}.");
                }

                // 1. Obtener ID del usuario desde el token de forma segura
                var id_usuario_token = User.ObtenerIdUsuario();

                if (!id_usuario_token.HasValue)
                {
                    return StatusCode(401, "401: No se pudo verificar la identidad desde el token.");
                }

                // 2. Comprobar permisos
                var es_admin = User.EsAdministrador();
                var es_parte_del_mensaje = response.IdComprador == id_usuario_token.Value || response.IdVendedor == id_usuario_token.Value;

                if (!es_parte_del_mensaje && !es_admin)
                {
                    return StatusCode(403, "403: No puedes ver un mensaje que no te involucra.");
                }

                return StatusCode(200, response);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"500 Error Interno: {ex.Message}");
            }
        }

        [HttpPost]
        public async Task<IActionResult> CrearContacto([FromBody] Contacto contacto)
        {
            try
            {
                if (contacto == null)
                {
                    return StatusCode(400, "400: Los datos del contacto no pueden ser nulos.");
                }

                if (string.IsNullOrWhiteSpace(contacto.Mensaje))
                {
                    return StatusCode(400, "400: El mensaje es obligatorio.");
                }

                // 1. Obtener el ID del usuario desde el token de forma segura
                var id_usuario_token = User.ObtenerIdUsuario();

                if (!id_usuario_token.HasValue)
                {
                    return StatusCode(401, "401: No se pudo verificar la identidad desde el token.");
                }

                Inmueble? inmueble = null;
                if (_inmueble_repository != null && contacto.IdInmueble > 0)
                {
                    inmueble = await _inmueble_repository.GetInmuebleById(contacto.IdInmueble);
                    if (inmueble != null && contacto.IdVendedor <= 0)
                    {
                        contacto.IdVendedor = inmueble.IdUsuario;
                    }
                }

                // 2. El remitente siempre es el usuario autenticado
                contacto.IdComprador = id_usuario_token.Value;
                contacto.Mensaje = contacto.Mensaje.Trim();
                contacto.Fecha = DateTime.UtcNow;

                var response = await _contacto_repository.PostContacto(contacto);
                if (!response)
                {
                    return StatusCode(500, "500: Error interno al intentar crear el recurso.");
                }

                await notificar_vendedor_por_correo(contacto, inmueble);

                return StatusCode(200, response);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"500 Error Interno: {ex.Message}");
            }
        }

        [HttpPut]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ActualizarContacto([FromBody] Contacto contacto)
        {
            try
            {
                if (User.Identity == null || !User.Identity.IsAuthenticated)
                {
                    return StatusCode(401, "401: Usuario no autenticado.");
                }

                if (contacto == null || contacto.IdContacto <= 0)
                {
                    return StatusCode(400, "400: Los datos para actualizar o el ID no son válidos.");
                }

                var exist = await _contacto_repository.GetContactoById(contacto.IdContacto);
                if (exist == null)
                {
                    return StatusCode(404, $"404: No se puede actualizar. El contacto con ID {contacto.IdContacto} no existe.");
                }

                exist.IdComprador = contacto.IdComprador;
                exist.IdVendedor = contacto.IdVendedor;
                exist.IdInmueble = contacto.IdInmueble;
                exist.Mensaje = contacto.Mensaje;
                exist.Fecha = contacto.Fecha;
                var response = await _contacto_repository.PutContacto(exist);
                return StatusCode(200, response);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"500 Error Interno: {ex.Message}");
            }
        }

        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> DeleteContacto(int id)
        {
            try
            {
                if (User.Identity == null || !User.Identity.IsAuthenticated)
                {
                    return StatusCode(401, "401: Usuario no autenticado.");
                }

                if (id <= 0)
                {
                    return StatusCode(400, "400: El ID del contacto no es válido.");
                }

                var exist = await _contacto_repository.GetContactoById(id);

                if (exist == null)
                {
                    return StatusCode(
                        404,
                        $"404: No se puede eliminar. El contacto con ID {id} no existe."
                    );
                }

                var response = await _contacto_repository.DeleteContacto(exist);

                return StatusCode(200, response);
            }
            catch (Exception)
            {
                return StatusCode(500, "500: Error interno del servidor.");
            }
        }

        private async Task notificar_vendedor_por_correo(Contacto contacto, Inmueble? inmueble)
        {
            if (_email_service == null || _usuario_repository == null || contacto.IdVendedor <= 0)
            {
                return;
            }

            try
            {
                var vendedor = await _usuario_repository.GetUsuarioById(contacto.IdVendedor);
                if (vendedor == null || string.IsNullOrWhiteSpace(vendedor.Correo))
                {
                    return;
                }

                var comprador = await _usuario_repository.GetUsuarioById(contacto.IdComprador);
                var nombre_vendedor = WebUtility.HtmlEncode(vendedor.Nombre ?? "Vendedor");
                var nombre_comprador = WebUtility.HtmlEncode(comprador?.Nombre ?? "Un comprador interesado");
                var correo_comprador = WebUtility.HtmlEncode(comprador?.Correo ?? "No especificado");
                var telefono_comprador = WebUtility.HtmlEncode(comprador?.Telefono ?? "No especificado");
                var titulo_inmueble = WebUtility.HtmlEncode(inmueble?.Titulo ?? $"Inmueble #{contacto.IdInmueble}");
                var mensaje_html = WebUtility.HtmlEncode(contacto.Mensaje);

                var cuerpo = $@"
                    <div style='font-family: Arial, sans-serif; padding: 20px;'>
                        <h2>Nuevo interesado en tu inmueble - Rever</h2>
                        <p>Hola <b>{nombre_vendedor}</b>,</p>
                        <p><b>{nombre_comprador}</b> te envió un mensaje por tu propiedad <b>{titulo_inmueble}</b>:</p>
                        <blockquote style='border-left: 3px solid #C5A365; padding-left: 12px; color: #374151;'>{mensaje_html}</blockquote>
                        <p><b>Datos de contacto:</b><br/>Correo: {correo_comprador}<br/>Teléfono: {telefono_comprador}</p>
                    </div>";

                await _email_service.SendEmailAsync(
                    vendedor.Correo,
                    $"Nuevo interesado en {inmueble?.Titulo ?? "tu inmueble"} - Rever",
                    cuerpo);
            }
            catch
            {
                // No bloquear el registro del contacto si falla el envío de correo
            }
        }
    }
}
