using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using rever.Models;
using rever.Repositories;
using rever.Repositories.Interfaces;
using System.Diagnostics.Contracts;

namespace rever.Controllers
{
    [Route("Api/[controller]")]
    [ApiController]
    [Authorize(Roles = "1")]
    public class EstadoPublicacionController : ControllerBase
    {
        private readonly IEstadoPublicacionRepository _estado_publicacion_repository;
        public EstadoPublicacionController(IEstadoPublicacionRepository repository)
        {
            _estado_publicacion_repository = repository;
        }

        [HttpGet]
        [AllowAnonymous]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ListarEstadoPublicacion()
        {
            try
            {
                var response = await _estado_publicacion_repository.GetEstadoPublicacion();
                if (response == null)
                {
                    return StatusCode(404, "404: No se encontraron estados de publicación registrados.");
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
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ObtenerEstadoPublicacion(int id)
        {
            try
            {
                if (id <= 0)
                {
                    return StatusCode(400, "400: El ID proporcionado no es válido.");
                }

                var response = await _estado_publicacion_repository.GetEstadoPublicacionById(id);
                if (response == null)
                {
                    return StatusCode(404, $"404: No se encontró el estado de publicación con ID {id}.");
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
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> CrearEstadoPublicacion([FromBody] EstadoPublicacion estado_publicacion)
        {
            try
            {
                if (User.Identity == null || !User.Identity.IsAuthenticated)
                {
                    return StatusCode(401, "401: Usuario no autenticado.");
                }

                if (estado_publicacion == null)
                {
                    return StatusCode(400, "400: Los datos del estado de publicación no pueden ser nulos.");
                }

                var response = await _estado_publicacion_repository.PostEstadoPublicacion(estado_publicacion);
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
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ActualizarEstadoPublicacion([FromBody] EstadoPublicacion estado_publicacion)
        {
            try
            {
                if (User.Identity == null || !User.Identity.IsAuthenticated)
                {
                    return StatusCode(401, "401: Usuario no autenticado.");
                }

                if (estado_publicacion == null || estado_publicacion.IdEstado <= 0)
                {
                    return StatusCode(400, "400: Los datos para actualizar o el ID no son válidos.");
                }

                var exist = await _estado_publicacion_repository.GetEstadoPublicacionById(estado_publicacion.IdEstado);
                if (exist == null)
                {
                    return StatusCode(404, $"404: No se puede actualizar. El estado de publicación con ID {estado_publicacion.IdEstado} no existe.");
                }

                exist.Nombre = estado_publicacion.Nombre;
                var response = await _estado_publicacion_repository.PutEstadoPublicacion(exist);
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
        public async Task<IActionResult> DeleteEstadoPublicacion(int id)
        {
            try
            {
                if (User.Identity == null || !User.Identity.IsAuthenticated)
                {
                    return StatusCode(401, "401: Estado de publicación no autenticado.");
                }

                if (id <= 0)
                {
                    return StatusCode(400, "400: El ID del estado de publicación no es válido.");
                }

                var exist = await _estado_publicacion_repository.GetEstadoPublicacionById(id);

                if (exist == null)
                {
                    return StatusCode(
                        404,
                        $"404: No se puede eliminar. El estado de publicación con ID {id} no existe."
                    );
                }

                var response = await _estado_publicacion_repository.DeleteEstadoPublicacion(exist);

                return StatusCode(200, response);
            }
            catch (Exception)
            {
                return StatusCode(500, "500: Error interno del servidor.");
            }
        }
    }
}
