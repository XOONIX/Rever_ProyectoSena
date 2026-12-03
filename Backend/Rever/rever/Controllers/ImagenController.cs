using Azure;
using Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using rever.Models;
using rever.Repositories.Interfaces;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace rever.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize (Roles = "1,2")]
    public class ImagenController : ControllerBase
    {
        private static readonly string[] extensiones_permitidas = [".jpg", ".jpeg", ".png", ".webp", ".gif", ".bmp"];
        private const long tamano_maximo_bytes = 10 * 1024 * 1024; // 10 MB

        private readonly IImagenRepository _imagen_repository;
        private readonly IInmuebleRepository _inmueble_repository;
        private readonly IBlobStorageService? _blob_storage_service;

        public ImagenController(
            IImagenRepository repository,
            IInmuebleRepository inmueble_repository,
            IBlobStorageService? blob_storage_service = null,
            IConfiguration? configuration = null)
        {
            _imagen_repository = repository;
            _inmueble_repository = inmueble_repository;
            _blob_storage_service = blob_storage_service ?? (configuration != null ? new BlobStorageService(configuration) : null);
        }

        [HttpPost("subir")]
        [RequestSizeLimit(12 * 1024 * 1024)]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status502BadGateway)]
        [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
        public async Task<IActionResult> SubirImagen(IFormFile? archivo)
        {
            try
            {
                if (archivo == null || archivo.Length == 0)
                {
                    return StatusCode(400, new { message = "Debes adjuntar un archivo de imagen válido." });
                }

                if (archivo.Length > tamano_maximo_bytes)
                {
                    return StatusCode(400, new { message = "La imagen supera el tamaño máximo permitido de 10 MB." });
                }

                var extension = Path.GetExtension(archivo.FileName ?? string.Empty).ToLowerInvariant();
                var tipo_mime = (archivo.ContentType ?? string.Empty).ToLowerInvariant();
                var es_imagen_valida =
                    (!string.IsNullOrEmpty(extension) && extensiones_permitidas.Contains(extension)) ||
                    (string.IsNullOrEmpty(extension) && tipo_mime.StartsWith("image/"));

                if (!es_imagen_valida || (!string.IsNullOrEmpty(tipo_mime) && !tipo_mime.StartsWith("image/")))
                {
                    return StatusCode(400, new { message = "Formato no permitido. Usa imágenes JPG, PNG, WEBP, GIF o BMP." });
                }

                if (_blob_storage_service == null || !_blob_storage_service.EstaConfigurado())
                {
                    return StatusCode(503, new
                    {
                        message = "Falta configurar Azure Blob Storage en Backend/Rever/rever/appsettings.json (AzureStorage:ConnectionString)."
                    });
                }

                await using var stream = archivo.OpenReadStream();
                var nombre_seguro = string.IsNullOrWhiteSpace(archivo.FileName) ? "imagen.png" : Path.GetFileName(archivo.FileName);
                var url_generada = await _blob_storage_service.SubirImagenAsync(stream, nombre_seguro, archivo.ContentType);

                if (string.IsNullOrWhiteSpace(url_generada))
                {
                    return StatusCode(502, new { message = "Azure Blob Storage no devolvió un enlace válido para la imagen." });
                }

                if (url_generada.Length > 500)
                {
                    return StatusCode(400, new { message = "El enlace generado supera el límite de 500 caracteres." });
                }

                return Ok(new { url = url_generada });
            }
            catch (RequestFailedException)
            {
                return StatusCode(502, new { message = "Azure Blob Storage rechazó la subida de la imagen. Verifica la cadena de conexión y los permisos del contenedor." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = $"Error interno al subir la imagen: {ex.Message}" });
            }
        }

        [HttpGet]
        [AllowAnonymous]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ListarImagen()
        {
            try
            {
                var response = await _imagen_repository.GetImagen();
                if (response == null)
                {
                    return StatusCode(404, "404: No se encontraron imágenes registradas.");
                }
                return StatusCode(200, response);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"500 Error Interno: {ex.Message}");
            }
        }

        [HttpGet("{id}")]
        [AllowAnonymous]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ObtenerImagen(int id)
        {
            try
            {
                if (id <= 0)
                {
                    return StatusCode(400, "400: El ID proporcionado no es válido.");
                }

                var response = await _imagen_repository.GetImagenById(id);
                if (response == null)
                {
                    return StatusCode(404, $"404: No se encontró la imagen con ID {id}.");
                }
                return StatusCode(200, response);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"500 Error Interno: {ex.Message}");
            }
        }

        [HttpPost]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> CrearImagen([FromBody] Imagen imagen)
        {
            try
            {
                if (imagen == null || imagen.IdInmueble <= 0)
                {
                    return StatusCode(400, "400: Los datos de la imagen no pueden ser nulos.");
                }

                var inmueble = await obtener_inmueble_por_id(imagen.IdInmueble);
                if (inmueble == null)
                {
                    return StatusCode(404, $"404: El inmueble con ID {imagen.IdInmueble} no existe.");
                }

                if (!User.EsDueñoOAdmin(inmueble.IdUsuario))
                {
                    return StatusCode(403, "403: No puedes agregar imágenes a un inmueble que no es tuyo.");
                }

                var response = await _imagen_repository.PostImagen(imagen);
                if (!response)
                {
                    return StatusCode(500, "500: Error interno al intentar crear el recurso.");
                }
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
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ActualizarImagen([FromBody] Imagen imagen)
        {
            try
            {
                if (imagen == null || imagen.IdImagen <= 0)
                {
                    return StatusCode(400, "400: Los datos para actualizar o el ID no son válidos.");
                }

                var exist = await _imagen_repository.GetImagenById(imagen.IdImagen);
                if (exist == null)
                {
                    return StatusCode(404, $"404: No se puede actualizar. La imagen con ID {imagen.IdImagen} no existe.");
                }

                var inmueble = await obtener_inmueble_por_id(exist.IdInmueble);
                if (inmueble == null || !User.EsDueñoOAdmin(inmueble.IdUsuario))
                {
                    return StatusCode(403, "403: No puedes modificar imágenes de un inmueble que no es tuyo.");
                }

                exist.Url = imagen.Url;
                exist.IdInmueble = imagen.IdInmueble;
                var response = await _imagen_repository.PutImagen(exist);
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
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> DeleteImagen(int id)
        {
            try
            {
                if (id <= 0)
                {
                    return StatusCode(400, "400: El ID de la imagen no es válido.");
                }

                var exist = await _imagen_repository.GetImagenById(id);
                if (exist == null)
                {
                    return StatusCode(404, $"404: No se puede eliminar. La imagen con ID {id} no existe.");
                }

                var inmueble = await obtener_inmueble_por_id(exist.IdInmueble);
                if (inmueble == null || !User.EsDueñoOAdmin(inmueble.IdUsuario))
                {
                    return StatusCode(403, "403: No puedes eliminar imágenes de un inmueble que no es tuyo.");
                }

                var response = await _imagen_repository.DeleteImagen(exist);
                if (response && _blob_storage_service != null)
                {
                    await _blob_storage_service.EliminarImagenPorUrlAsync(exist.Url);
                }
                return StatusCode(200, response);
            }
            catch (Exception)
            {
                return StatusCode(500, "500: Error interno del servidor.");
            }
        }

        private async Task<Inmueble?> obtener_inmueble_por_id(int id_inmueble)
        {
            return await _inmueble_repository.GetInmuebleById(id_inmueble);
        }

    }
}
