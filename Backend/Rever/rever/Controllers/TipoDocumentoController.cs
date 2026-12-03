using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using rever.Models;
using rever.Repositories.Interfaces;
using System;
using System.Threading.Tasks;

namespace rever.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TipoDocumentoController : ControllerBase
    {
        private readonly ITipoDocumentoRepository _tipo_documento_repository;

        public TipoDocumentoController(ITipoDocumentoRepository repository)
        {
            _tipo_documento_repository = repository;
        }

        [HttpGet]
        [AllowAnonymous]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ListarTiposActivos()
        {
            try
            {
                var tipos = await _tipo_documento_repository.GetTiposActivosAsync();
                return Ok(tipos);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"500 Error Interno: {ex.Message}");
            }
        }

        [HttpGet("todos")]
        [Authorize(Roles = "1")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ListarTodos()
        {
            try
            {
                var tipos = await _tipo_documento_repository.GetTodosAsync();
                return Ok(tipos);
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
        public async Task<IActionResult> ObtenerTipoDocumento(int id)
        {
            try
            {
                if (id <= 0)
                {
                    return StatusCode(400, "400: El ID proporcionado no es válido.");
                }

                var tipo = await _tipo_documento_repository.GetByIdAsync(id);
                if (tipo == null)
                {
                    return StatusCode(404, $"404: No se encontró el tipo de documento con ID {id}.");
                }

                return Ok(tipo);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"500 Error Interno: {ex.Message}");
            }
        }

        [HttpPost]
        [Authorize(Roles = "1")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> CrearTipoDocumento([FromBody] TipoDocumento tipo_documento)
        {
            try
            {
                if (tipo_documento == null || string.IsNullOrWhiteSpace(tipo_documento.Nombre))
                {
                    return StatusCode(400, "400: Los datos del tipo de documento no son válidos.");
                }

                tipo_documento.Nombre = tipo_documento.Nombre.Trim();
                tipo_documento.Descripcion = string.IsNullOrWhiteSpace(tipo_documento.Descripcion)
                    ? null
                    : tipo_documento.Descripcion.Trim();

                var guardado = await _tipo_documento_repository.PostTipoDocumentoAsync(tipo_documento);
                if (!guardado)
                {
                    return StatusCode(500, "500: Error interno al crear el tipo de documento.");
                }

                return Ok(tipo_documento);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"500 Error Interno: {ex.Message}");
            }
        }

        [HttpPut]
        [Authorize(Roles = "1")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ActualizarTipoDocumento([FromBody] TipoDocumento tipo_documento)
        {
            try
            {
                if (tipo_documento == null || tipo_documento.IdTipoDocumento <= 0 || string.IsNullOrWhiteSpace(tipo_documento.Nombre))
                {
                    return StatusCode(400, "400: Los datos para actualizar o el ID no son válidos.");
                }

                tipo_documento.Nombre = tipo_documento.Nombre.Trim();
                tipo_documento.Descripcion = string.IsNullOrWhiteSpace(tipo_documento.Descripcion)
                    ? null
                    : tipo_documento.Descripcion.Trim();

                var actualizado = await _tipo_documento_repository.PutTipoDocumentoAsync(tipo_documento);
                if (!actualizado)
                {
                    return StatusCode(404, $"404: No se encontró el tipo de documento con ID {tipo_documento.IdTipoDocumento}.");
                }

                return Ok(true);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"500 Error Interno: {ex.Message}");
            }
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "1")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> EliminarTipoDocumento(int id)
        {
            try
            {
                if (id <= 0)
                {
                    return StatusCode(400, "400: El ID proporcionado no es válido.");
                }

                var exist = await _tipo_documento_repository.GetByIdAsync(id);
                if (exist == null)
                {
                    return StatusCode(404, $"404: No se encontró el tipo de documento con ID {id}.");
                }

                var eliminado = await _tipo_documento_repository.DeleteTipoDocumentoAsync(exist);
                return Ok(eliminado);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"500 Error Interno: {ex.Message}");
            }
        }
    }
}
