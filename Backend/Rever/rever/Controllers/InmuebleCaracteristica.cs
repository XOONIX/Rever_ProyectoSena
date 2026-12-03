using rever.Repositories.Interfaces;
using Microsoft.AspNetCore.Mvc;
using rever.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using System;
using System.Threading.Tasks;

namespace rever.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "1,2")]
    public class InmuebleCaracteristicaController : ControllerBase
    {
        private readonly IInmuebleCaracteristicaRepository _inmueble_caracteristica_repository;
        private readonly IInmuebleRepository _inmueble_repository;

        public InmuebleCaracteristicaController(
            IInmuebleCaracteristicaRepository repository,
            IInmuebleRepository inmueble_repository)
        {
            _inmueble_caracteristica_repository = repository;
            _inmueble_repository = inmueble_repository;
        }

        [HttpGet]
        [AllowAnonymous]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ListarInmuebleCaracteristica()
        {
            try
            {
                var response = await _inmueble_caracteristica_repository.GetInmuebleCaracteristica();
                if (response == null)
                {
                    return StatusCode(404, "404: No se encontraron características de inmuebles registradas.");
                }
                return StatusCode(200, response);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"500 Error Interno: {ex.Message}");
            }
        }

        [HttpGet("{id1}/{id2}")]
        [AllowAnonymous]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ObtenerInmuebleCaracteristica(int id1, int id2)
        {
            try
            {
                if (id1 <= 0 || id2 <= 0)
                {
                    return StatusCode(400, "400: Los IDs proporcionados no son válidos.");
                }

                var response = await _inmueble_caracteristica_repository.GetByIds(id1, id2);
                if (response == null)
                {
                    return StatusCode(404, $"404: No se encontró la relación entre el Inmueble {id1} y la Característica {id2}.");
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
        public async Task<IActionResult> CrearInmuebleCaracteristica([FromBody] InmuebleCaracteristica inmueble_caracteristica)
        {
            try
            {
                if (inmueble_caracteristica == null || inmueble_caracteristica.IdInmueble <= 0)
                {
                    return StatusCode(400, "400: Los datos enviados no pueden ser nulos.");
                }

                var inmueble = await _inmueble_repository.GetInmuebleById(inmueble_caracteristica.IdInmueble);
                if (inmueble == null)
                {
                    return StatusCode(404, $"404: El inmueble con ID {inmueble_caracteristica.IdInmueble} no existe.");
                }

                if (!User.EsDueñoOAdmin(inmueble.IdUsuario))
                {
                    return StatusCode(403, "403: No puedes agregar características a un inmueble que no es tuyo.");
                }

                var response = await _inmueble_caracteristica_repository.PostInmuebleCaracteristica(inmueble_caracteristica);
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

        [HttpDelete("{id1}/{id2}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> EliminarInmuebleCaracteristica(int id1, int id2)
        {
            try
            {
                if (id1 <= 0 || id2 <= 0)
                {
                    return StatusCode(400, "400: Los datos para eliminar o los IDs no son válidos.");
                }

                var exist = await _inmueble_caracteristica_repository.GetByIds(id1, id2);
                if (exist == null)
                {
                    return StatusCode(404, "404: No se puede eliminar. La relación especificada no existe.");
                }

                var inmueble = await _inmueble_repository.GetInmuebleById(id1);
                if (inmueble == null || !User.EsDueñoOAdmin(inmueble.IdUsuario))
                {
                    return StatusCode(403, "403: No puedes eliminar características de un inmueble que no es tuyo.");
                }

                var response = await _inmueble_caracteristica_repository.DeleteInmuebleCaracteristica(exist);
                return StatusCode(200, response);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"500 Error Interno: {ex.Message}");
            }
        }
    }
}