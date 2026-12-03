using Azure;
using Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using rever.Dtos;
using rever.Models;
using rever.Repositories.Interfaces;
using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading.Tasks;

namespace rever.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "1,2")]
    public class DocumentoInmuebleController : ControllerBase
    {
        private static readonly string[] extensiones_permitidas = [".pdf", ".jpg", ".jpeg", ".png", ".webp"];
        private static readonly string[] mimes_permitidos = ["application/pdf", "image/jpeg", "image/jpg", "image/png", "image/webp"];
        private const long tamano_maximo_bytes = 15 * 1024 * 1024; // 15 MB

        private readonly IDocumentoInmuebleRepository _documento_repository;
        private readonly ITipoDocumentoRepository _tipo_documento_repository;
        private readonly IInmuebleRepository _inmueble_repository;
        private readonly IBlobStorageService? _blob_storage_service;
        private readonly IEmailService? _email_service;

        public DocumentoInmuebleController(
            IDocumentoInmuebleRepository documento_repository,
            ITipoDocumentoRepository tipo_documento_repository,
            IInmuebleRepository inmueble_repository,
            IBlobStorageService? blob_storage_service = null,
            IEmailService? email_service = null,
            IConfiguration? configuration = null)
        {
            _documento_repository = documento_repository;
            _tipo_documento_repository = tipo_documento_repository;
            _inmueble_repository = inmueble_repository;
            _email_service = email_service;
            _blob_storage_service = blob_storage_service ?? (configuration != null ? new BlobStorageService(configuration) : null);
        }

        [HttpPost("subir")]
        [RequestSizeLimit(16 * 1024 * 1024)]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status502BadGateway)]
        [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
        public async Task<IActionResult> SubirDocumento([FromForm] int idInmueble, [FromForm] int idTipoDocumento, IFormFile? archivo)
        {
            try
            {
                if (idInmueble <= 0 || idTipoDocumento <= 0)
                {
                    return StatusCode(400, "400: El inmueble y el tipo de documento son obligatorios.");
                }

                if (archivo == null || archivo.Length == 0)
                {
                    return StatusCode(400, new { message = "Debes adjuntar un archivo válido (PDF o imagen)." });
                }

                if (archivo.Length > tamano_maximo_bytes)
                {
                    return StatusCode(400, new { message = "El documento supera el tamaño máximo permitido de 15 MB." });
                }

                var extension = Path.GetExtension(archivo.FileName ?? string.Empty).ToLowerInvariant();
                var tipo_mime = (archivo.ContentType ?? string.Empty).Trim().ToLowerInvariant();
                var extension_valida = !string.IsNullOrEmpty(extension) && extensiones_permitidas.Contains(extension);
                var mime_valido = string.IsNullOrEmpty(tipo_mime) || mimes_permitidos.Contains(tipo_mime);

                if (!extension_valida || !mime_valido)
                {
                    return StatusCode(400, new { message = "Formato no permitido. Usa archivos PDF, JPG, PNG o WEBP." });
                }

                var inmueble = await _inmueble_repository.GetInmuebleById(idInmueble);
                if (inmueble == null)
                {
                    return StatusCode(404, $"404: El inmueble con ID {idInmueble} no existe.");
                }

                if (!User.EsDueñoOAdmin(inmueble.IdUsuario))
                {
                    return StatusCode(403, "403: No puedes subir documentos a un inmueble que no es tuyo.");
                }

                var tipo_documento = await _tipo_documento_repository.GetByIdAsync(idTipoDocumento);
                if (tipo_documento == null)
                {
                    return StatusCode(404, $"404: El tipo de documento con ID {idTipoDocumento} no existe.");
                }

                if (!tipo_documento.Activo)
                {
                    return StatusCode(400, "400: El tipo de documento seleccionado no está activo.");
                }

                if (_blob_storage_service == null || !_blob_storage_service.EstaConfigurado())
                {
                    return StatusCode(503, new
                    {
                        message = "Falta configurar Azure Blob Storage en Backend/Rever/rever/appsettings.json (AzureStorage:ConnectionString)."
                    });
                }

                var nombre_original = string.IsNullOrWhiteSpace(archivo.FileName)
                    ? $"documento{extension}"
                    : Path.GetFileName(archivo.FileName);
                if (nombre_original.Length > 150)
                {
                    nombre_original = nombre_original[..150];
                }

                await using var stream = archivo.OpenReadStream();
                var blob_name = await _blob_storage_service.SubirDocumentoPrivadoAsync(stream, nombre_original, archivo.ContentType);

                if (string.IsNullOrWhiteSpace(blob_name))
                {
                    return StatusCode(502, new { message = "Azure Blob Storage no devolvió una ruta válida para el documento." });
                }

                var existente = await _documento_repository.GetExistentePorTipoAsync(idInmueble, idTipoDocumento);
                if (existente != null)
                {
                    var blob_anterior = existente.UrlArchivo;
                    existente.UrlArchivo = blob_name;
                    existente.NombreOriginal = nombre_original;
                    existente.EstadoValidacion = "pendiente";
                    existente.Observacion = null;
                    existente.IdRevisor = null;
                    existente.FechaRevision = null;
                    existente.FechaSubida = DateTime.UtcNow;

                    var actualizado = await _documento_repository.PutDocumentoAsync(existente);
                    if (!actualizado)
                    {
                        return StatusCode(500, "500: No se pudo actualizar el documento en la base de datos.");
                    }

                    if (!string.IsNullOrWhiteSpace(blob_anterior) && !string.Equals(blob_anterior, blob_name, StringComparison.Ordinal))
                    {
                        await _blob_storage_service.EliminarDocumentoPrivadoAsync(blob_anterior);
                    }

                    return Ok(MapearRespuesta(existente, tipo_documento));
                }

                var nuevo = new DocumentoInmueble
                {
                    IdInmueble = idInmueble,
                    IdTipoDocumento = idTipoDocumento,
                    UrlArchivo = blob_name,
                    NombreOriginal = nombre_original,
                    EstadoValidacion = "pendiente",
                    FechaSubida = DateTime.UtcNow
                };

                var creado = await _documento_repository.PostDocumentoAsync(nuevo);
                if (!creado)
                {
                    return StatusCode(500, "500: No se pudo guardar el documento en la base de datos.");
                }

                return Ok(MapearRespuesta(nuevo, tipo_documento));
            }
            catch (RequestFailedException)
            {
                return StatusCode(502, new { message = "Azure Blob Storage rechazó la subida del documento." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"500 Error Interno: {ex.Message}");
            }
        }

        [HttpGet("inmueble/{idInmueble}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> ObtenerDocumentosInmueble(int idInmueble)
        {
            try
            {
                if (idInmueble <= 0)
                {
                    return StatusCode(400, "400: El ID del inmueble no es válido.");
                }

                var inmueble = await _inmueble_repository.GetInmuebleById(idInmueble);
                if (inmueble == null)
                {
                    return StatusCode(404, $"404: El inmueble con ID {idInmueble} no existe.");
                }

                if (!User.EsDueñoOAdmin(inmueble.IdUsuario))
                {
                    return StatusCode(403, "403: No tienes permiso para consultar los documentos de este inmueble.");
                }

                var resumen = await _documento_repository.ObtenerResumenValidacionAsync(idInmueble);
                return Ok(resumen);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"500 Error Interno: {ex.Message}");
            }
        }

        [HttpGet("pendientes")]
        [Authorize(Roles = "1")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ListarPendientes()
        {
            try
            {
                var pendientes = await _documento_repository.GetPendientesAsync();
                return Ok(pendientes);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"500 Error Interno: {ex.Message}");
            }
        }

        [HttpPatch("{id}/revisar")]
        [Authorize(Roles = "1")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> RevisarDocumento(int id, [FromBody] RevisarDocumentoDto dto)
        {
            try
            {
                if (id <= 0 || dto == null || string.IsNullOrWhiteSpace(dto.EstadoValidacion))
                {
                    return StatusCode(400, "400: Los datos de revisión no son válidos.");
                }

                var estado = dto.EstadoValidacion.Trim().ToLowerInvariant();
                if (estado != "aprobado" && estado != "rechazado")
                {
                    return StatusCode(400, "400: El estado de validación debe ser 'aprobado' o 'rechazado'.");
                }

                if (estado == "rechazado" && string.IsNullOrWhiteSpace(dto.Observacion))
                {
                    return StatusCode(400, "400: Debes indicar una observación al rechazar un documento.");
                }

                var doc = await _documento_repository.GetByIdAsync(id);
                if (doc == null)
                {
                    return StatusCode(404, $"404: No se encontró el documento con ID {id}.");
                }

                doc.EstadoValidacion = estado;
                doc.Observacion = string.IsNullOrWhiteSpace(dto.Observacion) ? null : dto.Observacion.Trim();
                doc.IdRevisor = User.ObtenerIdUsuario();
                doc.FechaRevision = DateTime.UtcNow;

                var actualizado = await _documento_repository.PutDocumentoAsync(doc);
                if (!actualizado)
                {
                    return StatusCode(500, "500: No se pudo actualizar la revisión del documento.");
                }

                await notificar_revision_por_correo(doc);

                return Ok(MapearRespuesta(doc, doc.TipoDocumento));
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"500 Error Interno: {ex.Message}");
            }
        }

        [HttpGet("{id}/descargar")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
        public async Task<IActionResult> DescargarDocumento(int id)
        {
            try
            {
                if (id <= 0)
                {
                    return StatusCode(400, "400: El ID del documento no es válido.");
                }

                var doc = await _documento_repository.GetByIdAsync(id);
                if (doc == null)
                {
                    return StatusCode(404, $"404: No se encontró el documento con ID {id}.");
                }

                var inmueble = doc.Inmueble ?? await _inmueble_repository.GetInmuebleById(doc.IdInmueble);
                if (inmueble == null)
                {
                    return StatusCode(404, $"404: El inmueble asociado con ID {doc.IdInmueble} no existe.");
                }

                if (!User.EsDueñoOAdmin(inmueble.IdUsuario))
                {
                    return StatusCode(403, "403: No tienes permiso para descargar este documento.");
                }

                if (_blob_storage_service == null || !_blob_storage_service.EstaConfigurado())
                {
                    return StatusCode(503, new
                    {
                        message = "Falta configurar Azure Blob Storage en Backend/Rever/rever/appsettings.json (AzureStorage:ConnectionString)."
                    });
                }

                var archivo = await _blob_storage_service.DescargarDocumentoPrivadoAsync(doc.UrlArchivo);
                if (archivo == null)
                {
                    return StatusCode(404, "404: El archivo del documento no se encontró en el almacenamiento.");
                }

                var nombre_descarga = string.IsNullOrWhiteSpace(doc.NombreOriginal)
                    ? archivo.Value.NombreArchivo
                    : doc.NombreOriginal;

                return File(archivo.Value.Contenido, archivo.Value.ContentType, nombre_descarga);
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
        public async Task<IActionResult> EliminarDocumento(int id)
        {
            try
            {
                if (id <= 0)
                {
                    return StatusCode(400, "400: El ID del documento no es válido.");
                }

                var doc = await _documento_repository.GetByIdAsync(id);
                if (doc == null)
                {
                    return StatusCode(404, $"404: No se encontró el documento con ID {id}.");
                }

                var inmueble = doc.Inmueble ?? await _inmueble_repository.GetInmuebleById(doc.IdInmueble);
                if (inmueble == null || !User.EsDueñoOAdmin(inmueble.IdUsuario))
                {
                    return StatusCode(403, "403: No tienes permiso para eliminar este documento.");
                }

                var blob_name = doc.UrlArchivo;
                var eliminado = await _documento_repository.DeleteDocumentoAsync(doc);
                if (eliminado && _blob_storage_service != null)
                {
                    await _blob_storage_service.EliminarDocumentoPrivadoAsync(blob_name);
                }

                return StatusCode(200, eliminado);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"500 Error Interno: {ex.Message}");
            }
        }

        private async Task notificar_revision_por_correo(DocumentoInmueble doc)
        {
            if (_email_service == null || doc.Inmueble?.Usuario == null || string.IsNullOrWhiteSpace(doc.Inmueble.Usuario.Correo))
            {
                return;
            }

            try
            {
                var tipo_nombre = WebUtility.HtmlEncode(doc.TipoDocumento?.Nombre ?? "Documento del inmueble");
                var titulo_inmueble = WebUtility.HtmlEncode(doc.Inmueble.Titulo ?? $"Inmueble #{doc.IdInmueble}");
                var nombre_usuario = WebUtility.HtmlEncode(doc.Inmueble.Usuario.Nombre ?? "Propietario");
                var estado_texto = doc.EstadoValidacion == "aprobado" ? "APROBADO" : "RECHAZADO";
                var observacion_html = string.IsNullOrWhiteSpace(doc.Observacion)
                    ? string.Empty
                    : $"<p><b>Observación:</b> {WebUtility.HtmlEncode(doc.Observacion)}</p>";

                var cuerpo = $@"
                    <div style='font-family: Arial, sans-serif; padding: 20px;'>
                        <h2>Actualización de documento - Rever</h2>
                        <p>Hola <b>{nombre_usuario}</b>,</p>
                        <p>El documento <b>{tipo_nombre}</b> para tu inmueble <b>{titulo_inmueble}</b> ha sido <b>{estado_texto}</b>.</p>
                        {observacion_html}
                    </div>";

                await _email_service.SendEmailAsync(
                    doc.Inmueble.Usuario.Correo,
                    $"Documento {estado_texto.ToLowerInvariant()} - Rever",
                    cuerpo);
            }
            catch
            {
                // No interrumpir la revisión administrativa si el envío SMTP falla
            }
        }

        private static DocumentoInmuebleRespuestaDto MapearRespuesta(DocumentoInmueble doc, TipoDocumento? tipo)
        {
            return new DocumentoInmuebleRespuestaDto
            {
                IdDocumento = doc.IdDocumento,
                IdInmueble = doc.IdInmueble,
                IdTipoDocumento = doc.IdTipoDocumento,
                NombreTipoDocumento = tipo?.Nombre ?? doc.TipoDocumento?.Nombre,
                EsObligatorio = tipo?.EsObligatorio ?? doc.TipoDocumento?.EsObligatorio ?? false,
                NombreOriginal = doc.NombreOriginal,
                EstadoValidacion = doc.EstadoValidacion,
                Observacion = doc.Observacion,
                IdRevisor = doc.IdRevisor,
                NombreRevisor = doc.Revisor?.Nombre,
                FechaSubida = doc.FechaSubida,
                FechaRevision = doc.FechaRevision
            };
        }
    }
}
