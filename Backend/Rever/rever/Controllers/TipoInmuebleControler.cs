using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using rever.Models;
using rever.Repositories;
using rever.Repositories.Interfaces;
using System;
using System.Threading.Tasks;

namespace rever.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "1")]
    public class TipoInmuebleController : ControllerBase
    {
        private readonly ITipoInmuebleRepository _tipo_inmueble_repository;

        public TipoInmuebleController(ITipoInmuebleRepository repository)
        {
            _tipo_inmueble_repository = repository;
        }

        [HttpGet]
        [AllowAnonymous]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ListarTipoInmueble()
        {
            try
            {
                var response = await _tipo_inmueble_repository.GetTipoInmueble();

                if (response == null)
                {
                    return StatusCode(404, "404: No se encontraron tipos de inmueble registrados.");
                }

                return StatusCode(200, response);
            }
            catch (Exception)
            {
                return StatusCode(500, "500: Error interno del servidor.");
            }
        }

        [HttpGet("{id}")]
        [AllowAnonymous]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ObtenerTipoInmueble(int id)
        {
            try
            {
                if (id <= 0)
                {
                    return StatusCode(400, "400: El ID proporcionado no es válido.");
                }

                var exist = await _tipo_inmueble_repository.GetTipoInmuebleById(id);

                if (exist == null)
                {
                    return StatusCode(404, $"404: No se encontró el tipo de inmueble con ID {id}.");
                }

                return StatusCode(200, exist);
            }
            catch (Exception)
            {
                return StatusCode(500, "500: Error interno del servidor.");
            }
        }

        [HttpPost]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> CrearTipoInmueble([FromBody] TipoInmueble tipo_inmueble)
        {
            try
            {
                if (User.Identity == null || !User.Identity.IsAuthenticated)
                {
                    return StatusCode(401, "401: Usuario no autenticado.");
                }

                if (tipo_inmueble == null)
                {
                    return StatusCode(400, "400: Los datos del tipo de inmueble no pueden ser nulos.");
                }

                var response = await _tipo_inmueble_repository.PostTipoInmueble(tipo_inmueble);

                if (!response)
                {
                    return StatusCode(500, "500: Error interno al intentar crear el recurso.");
                }

                return StatusCode(200, response);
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
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ActualizarTipoInmueble([FromBody] TipoInmueble tipo_inmueble)
        {
            try
            {
                if (User.Identity == null || !User.Identity.IsAuthenticated)
                {
                    return StatusCode(401, "401: Usuario no autenticado.");
                }

                if (tipo_inmueble == null || tipo_inmueble.IdTipo <= 0)
                {
                    return StatusCode(400, "400: Los datos para actualizar o el ID no son válidos.");
                }

                var exist = await _tipo_inmueble_repository.GetTipoInmuebleById(
                    tipo_inmueble.IdTipo);

                if (exist == null)
                {
                    return StatusCode(
                        404,$"404: No se puede actualizar. El tipo de inmueble con ID {tipo_inmueble.IdTipo} no existe."
                    );
                }

                exist.Nombre = tipo_inmueble.Nombre;

                var response = await _tipo_inmueble_repository.PutTipoInmueble(exist);

                return StatusCode(200, response);
            }
            catch (Exception)
            {
                return StatusCode(500, "500: Error interno del servidor.");
            }
        }
        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> EliminarTipoInmueble(int id)
        {
            try
            {
                if (User.Identity == null || !User.Identity.IsAuthenticated)
                {
                    return StatusCode(401, "401: Usuario no autenticado.");
                }

                if (id <= 0)
                {
                    return StatusCode(400, "400: Los datos para eliminar o el ID no son válidos.");
                }

                var exist = await _tipo_inmueble_repository.GetTipoInmuebleById(id);
                if (exist == null)
                {
                    return StatusCode(404, $"404: No se puede eliminar. El tipo de inmueble con ID {id} no existe.");
                }

                var response = await _tipo_inmueble_repository.DeleteTipoInmueble(exist);
                return StatusCode(200, response);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"500 Error Interno: {ex.Message}");
            }
        }
    }
}
