using Azure;
using Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using rever.Dtos;
using rever.Models;
using rever.Repositories.Interfaces;
using System;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace rever.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "1,2,3")]
    public class UsuarioController : ControllerBase
    {
        private const long tamano_maximo_foto_bytes = 10 * 1024 * 1024; // 10 MB

        private readonly IUsuarioRepository _usuario_repository;
        private readonly IBlobStorageService? _blob_storage_service;
        private readonly IConfiguration? _configuration;

        public UsuarioController(
            IUsuarioRepository repository,
            IBlobStorageService? blob_storage_service = null,
            IConfiguration? configuration = null)
        {
            _usuario_repository = repository;
            _configuration = configuration;
            _blob_storage_service = blob_storage_service ?? (configuration != null ? new BlobStorageService(configuration) : null);
        }

        [HttpGet]
        [Authorize(Roles = "1")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ListarUsuario()
        {
            try
            {
                if (User.Identity == null || !User.Identity.IsAuthenticated)
                {
                    return StatusCode(401, "401: Usuario no autenticado.");
                }

                var response = await _usuario_repository.GetUsuario();

                if (response == null)
                {
                    return StatusCode(404, "404: No se encontraron usuarios registrados.");
                }

                return StatusCode(200, response);
            }
            catch (Exception)
            {
                return StatusCode(500, "500: Error interno del servidor.");
            }
        }

        [HttpGet("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ObtenerUsuario(int id)
        {
            try
            {
                var id_usuario_token = User.ObtenerIdUsuario();
                var es_administrador = User.EsAdministrador() || User.IsInRole("administrador");

                if (id <= 0)
                {
                    return StatusCode(400, "400: El ID proporcionado no es válido.");
                }

                if (id != id_usuario_token && !es_administrador)
                {
                    return StatusCode(403, "403: No puedes ver el perfil de otro usuario.");
                }

                if (User.Identity == null || !User.Identity.IsAuthenticated)
                {
                    return StatusCode(401, "401: Usuario no autenticado.");
                }

                var exist = await _usuario_repository.GetUsuarioById(id);

                if (exist == null)
                {
                    return StatusCode(404, $"404: No se encontró el usuario con ID {id}.");
                }

                return StatusCode(200, exist);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"500: Error interno del servidor. Detalle: {ex.Message} | Inner: {ex.InnerException?.Message}");
            }
        }

        [HttpPost]
        [AllowAnonymous]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> CrearUsuario([FromBody] Usuario usuario)
        {
            try
            {
                if (usuario == null || string.IsNullOrWhiteSpace(usuario.Correo) || string.IsNullOrWhiteSpace(usuario.Contraseña))
                {
                    return StatusCode(400, "400: Los datos del usuario o la contraseña no pueden estar vacíos.");
                }

                // 1. Validar que el correo no esté registrado previamente
                var usuario_existente = await _usuario_repository.GetByEmailWithRolAsync(usuario.Correo);
                if (usuario_existente != null)
                {
                    return StatusCode(400, "400: El correo ya se encuentra registrado.");
                }

                // 2. Verificar si quien hace la petición es administrador
                bool es_administrador = User.EsAdministrador();

                if (!es_administrador && usuario.IdRol == 1)
                {
                    return StatusCode(403, "403: No tienes permisos para crear usuarios con rol 1.");
                }

                // Si tampoco especifica un rol permitido (solo 2 o 3 para usuarios normales)
                if (!es_administrador && (usuario.IdRol != 2 && usuario.IdRol != 3))
                {
                    return StatusCode(400, "400: Solo se permite la creación de usuarios con rol 2 o 3.");
                }

                // 4. Hashear la contraseña ANTES de guardar
                usuario.Contraseña = BCrypt.Net.BCrypt.HashPassword(usuario.Contraseña);

                var response = await _usuario_repository.PostUsuario(usuario);

                if (!response)
                {
                    return StatusCode(500, "500: Error interno al intentar crear el recurso.");
                }

                usuario.Contraseña = null!;

                return StatusCode(200, usuario);
            }
            catch (Exception)
            {
                return StatusCode(500, "500: Error interno del servidor.");
            }
        }

        [HttpPut]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ActualizarUsuario([FromBody] Usuario usuario)
        {
            try
            {
                // 1. Validar que el cuerpo de la petición no sea nulo y tenga un ID válido
                if (usuario == null || usuario.IdUsuario <= 0)
                {
                    return StatusCode(400, "400: Los datos para actualizar o el ID no son válidos.");
                }

                // 2. Verificar permisos: dueño de la cuenta o administrador
                if (!User.EsDueñoOAdmin(usuario.IdUsuario))
                {
                    return StatusCode(403, "403: No puedes actualizar la cuenta de otro usuario.");
                }

                // 3. Verificar existencia del usuario en la base de datos
                var exist = await _usuario_repository.GetUsuarioById(usuario.IdUsuario);

                if (exist == null)
                {
                    return StatusCode(404, $"404: No se puede actualizar. El usuario con ID {usuario.IdUsuario} no existe.");
                }

                // 4. Actualizar propiedades
                exist.Nombre = usuario.Nombre;
                exist.Correo = usuario.Correo;
                exist.Telefono = usuario.Telefono;
                if (User.EsAdministrador() || usuario.IdRol != 1)
                {
                    exist.IdRol = usuario.IdRol;
                }

                if (usuario.FotoPerfilUrl != null)
                {
                    exist.FotoPerfilUrl = string.IsNullOrWhiteSpace(usuario.FotoPerfilUrl) ? null : usuario.FotoPerfilUrl.Trim();
                }

                if (!string.IsNullOrWhiteSpace(usuario.Contraseña))
                {
                    exist.Contraseña = BCrypt.Net.BCrypt.HashPassword(usuario.Contraseña);
                }

                var response = await _usuario_repository.PutUsuario(exist);

                // Ocultar la contraseña antes de devolver el objeto al cliente
                exist.Contraseña = null!;

                return StatusCode(200, exist);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"500: Error interno del servidor. Detalle: {ex.Message}");
            }
        }

        [HttpPut("perfil")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ActualizarPerfil([FromBody] ActualizarUsuarioDto dto)
        {
            try
            {
                if (dto == null || dto.IdUsuario <= 0)
                {
                    return StatusCode(400, "400: Los datos para actualizar o el ID no son válidos.");
                }

                if (!User.EsDueñoOAdmin(dto.IdUsuario))
                {
                    return StatusCode(403, "403: No puedes actualizar la cuenta de otro usuario.");
                }

                var exist = await _usuario_repository.GetUsuarioById(dto.IdUsuario);
                if (exist == null)
                {
                    return StatusCode(404, $"404: No se puede actualizar. El usuario con ID {dto.IdUsuario} no existe.");
                }

                if (!string.IsNullOrWhiteSpace(dto.NuevaContraseña))
                {
                    if (dto.NuevaContraseña.Length < 8)
                    {
                        return StatusCode(400, "400: La nueva contraseña debe tener al menos 8 caracteres.");
                    }

                    exist.Contraseña = BCrypt.Net.BCrypt.HashPassword(dto.NuevaContraseña);
                }

                if (dto.IdRol.HasValue && dto.IdRol.Value != exist.IdRol)
                {
                    bool es_admin = User.EsAdministrador();
                    if (!es_admin && dto.IdRol.Value == 1)
                    {
                        return StatusCode(403, "403: No tienes permisos para asignarte el rol de administrador.");
                    }

                    if (!es_admin && dto.IdRol.Value != 2 && dto.IdRol.Value != 3)
                    {
                        return StatusCode(400, "400: Solo se permite seleccionar rol de vendedor (2) o comprador (3).");
                    }

                    exist.IdRol = dto.IdRol.Value;
                }

                exist.Nombre = dto.Nombre.Trim();
                exist.Telefono = dto.Telefono.Trim();

                if (dto.FotoPerfilUrl != null)
                {
                    exist.FotoPerfilUrl = string.IsNullOrWhiteSpace(dto.FotoPerfilUrl) ? null : dto.FotoPerfilUrl.Trim();
                }

                var actualizado = await _usuario_repository.PutUsuario(exist);
                if (!actualizado)
                {
                    return StatusCode(500, "500: No se pudo actualizar el perfil.");
                }

                exist.Contraseña = null!;
                exist.TokenConfirmacion = null;
                exist.TokenRecuperacion = null;

                return StatusCode(200, exist);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"500: Error interno del servidor. Detalle: {ex.Message}");
            }
        }

        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> DeleteUsuario(int id)
        {
            try
            {
                if (id <= 0)
                {
                    return StatusCode(400, "400: El ID del usuario no es válido.");
                }

                // 1. Obtener ID del token de forma segura
                var id_usuario_token = User.ObtenerIdUsuario();

                if (!id_usuario_token.HasValue)
                {
                    return StatusCode(401, "401: No se pudo verificar la identidad desde el token.");
                }

                // 2. Comparar si es dueño del usuario o administrador
                if (!User.EsDueñoOAdmin(id))
                {
                    return StatusCode(403, "403: No puedes eliminar la cuenta de otro usuario.");
                }

                var exist = await _usuario_repository.GetUsuarioById(id);

                if (exist == null)
                {
                    return StatusCode(404, $"404: No se puede eliminar. El usuario con ID {id} no existe.");
                }

                var response = await _usuario_repository.DeleteUsuario(exist);

                return StatusCode(200, response);
            }
            catch (DbUpdateException)
            {
                return StatusCode(409, "409: No se puede eliminar el usuario porque tiene inmuebles o contactos asociados.");
            }
            catch (Exception)
            {
                return StatusCode(500, "500: Error interno del servidor.");
            }
        }

        [HttpPost("{id}/foto")]
        [RequestSizeLimit(12 * 1024 * 1024)]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status502BadGateway)]
        [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
        public async Task<IActionResult> SubirFotoPerfil(int id, IFormFile? archivo)
        {
            try
            {
                if (User.Identity == null || !User.Identity.IsAuthenticated)
                {
                    return StatusCode(401, "401: Usuario no autenticado.");
                }

                if (id <= 0)
                {
                    return StatusCode(400, "400: El ID del usuario no es válido.");
                }

                if (!User.EsDueñoOAdmin(id))
                {
                    return StatusCode(403, "403: No puedes modificar la foto de perfil de otro usuario.");
                }

                var validacion = ArchivoValidador.ValidarImagenEstandar(
                    archivo,
                    tamano_maximo_foto_bytes,
                    "Debes adjuntar una imagen de perfil válida.");
                if (!validacion.EsValido)
                {
                    return StatusCode(400, new { message = validacion.Error });
                }

                var exist = await _usuario_repository.GetUsuarioById(id);
                if (exist == null)
                {
                    return StatusCode(404, $"404: No se encontró el usuario con ID {id}.");
                }

                if (_blob_storage_service == null || !_blob_storage_service.EstaConfigurado())
                {
                    return StatusCode(503, new
                    {
                        message = "Falta configurar Azure Blob Storage en Backend/Rever/rever/appsettings.json (AzureStorage:ConnectionString)."
                    });
                }

                var carpeta_perfiles = _configuration?["AzureStorage:CarpetaPerfiles"];
                if (string.IsNullOrWhiteSpace(carpeta_perfiles))
                {
                    carpeta_perfiles = "imagenperfil";
                }

                await using var stream = archivo!.OpenReadStream();
                var nombre_base = Path.GetFileName(archivo.FileName ?? string.Empty);
                var nombre_seguro = string.IsNullOrWhiteSpace(nombre_base)
                    ? $"perfil{validacion.ExtensionCanonica}"
                    : string.IsNullOrEmpty(Path.GetExtension(nombre_base))
                        ? $"{nombre_base}{validacion.ExtensionCanonica}"
                        : nombre_base;
                var url_generada = await _blob_storage_service.SubirImagenEnCarpetaAsync(
                    stream,
                    nombre_seguro,
                    validacion.ContentTypeCanonico,
                    carpeta_perfiles);

                if (string.IsNullOrWhiteSpace(url_generada))
                {
                    return StatusCode(502, new { message = "Azure Blob Storage no devolvió un enlace válido para la imagen." });
                }

                if (url_generada.Length > 500)
                {
                    return StatusCode(400, new { message = "El enlace generado supera el límite de 500 caracteres." });
                }

                var foto_anterior = exist.FotoPerfilUrl;
                exist.FotoPerfilUrl = url_generada;
                var actualizado = await _usuario_repository.PutUsuario(exist);
                if (!actualizado)
                {
                    return StatusCode(500, "500: No se pudo guardar la foto de perfil.");
                }

                if (!string.IsNullOrWhiteSpace(foto_anterior) && !string.Equals(foto_anterior, url_generada, StringComparison.OrdinalIgnoreCase))
                {
                    await _blob_storage_service.EliminarImagenPorUrlAsync(foto_anterior);
                }

                return Ok(new { idUsuario = id, fotoPerfilUrl = url_generada });
            }
            catch (RequestFailedException)
            {
                return StatusCode(502, new { message = "Azure Blob Storage rechazó la subida de la imagen de perfil." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"500: Error interno al subir la foto de perfil: {ex.Message}");
            }
        }

        [HttpDelete("{id}/foto")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> EliminarFotoPerfil(int id)
        {
            try
            {
                if (User.Identity == null || !User.Identity.IsAuthenticated)
                {
                    return StatusCode(401, "401: Usuario no autenticado.");
                }

                if (id <= 0)
                {
                    return StatusCode(400, "400: El ID del usuario no es válido.");
                }

                if (!User.EsDueñoOAdmin(id))
                {
                    return StatusCode(403, "403: No puedes eliminar la foto de perfil de otro usuario.");
                }

                var exist = await _usuario_repository.GetUsuarioById(id);
                if (exist == null)
                {
                    return StatusCode(404, $"404: No se encontró el usuario con ID {id}.");
                }

                var foto_anterior = exist.FotoPerfilUrl;
                exist.FotoPerfilUrl = null;
                var actualizado = await _usuario_repository.PutUsuario(exist);
                if (!actualizado)
                {
                    return StatusCode(500, "500: No se pudo actualizar la foto de perfil.");
                }

                if (!string.IsNullOrWhiteSpace(foto_anterior) && _blob_storage_service != null)
                {
                    await _blob_storage_service.EliminarImagenPorUrlAsync(foto_anterior);
                }

                return Ok(new { idUsuario = id, fotoPerfilUrl = (string?)null, message = "Foto de perfil eliminada correctamente." });
            }
            catch (Exception)
            {
                return StatusCode(500, "500: Error interno del servidor.");
            }
        }
    }
}
