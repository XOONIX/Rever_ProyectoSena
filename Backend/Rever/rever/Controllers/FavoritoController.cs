using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using rever.Repositories.Interfaces;
using System;
using System.Threading.Tasks;

namespace rever.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "1,3")]
    public class FavoritoController : ControllerBase
    {
        private readonly IFavoritoRepository _favorito_repository;
        private readonly IInmuebleRepository _inmueble_repository;

        public FavoritoController(IFavoritoRepository favorito_repository, IInmuebleRepository inmueble_repository)
        {
            _favorito_repository = favorito_repository;
            _inmueble_repository = inmueble_repository;
        }

        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ListarMisFavoritos()
        {
            try
            {
                var id_usuario = User.ObtenerIdUsuario();
                if (!id_usuario.HasValue)
                {
                    return StatusCode(401, "401: No se pudo verificar la identidad desde el token.");
                }

                var favoritos = await _favorito_repository.GetFavoritosByUsuarioAsync(id_usuario.Value);
                return Ok(favoritos);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"500 Error Interno: {ex.Message}");
            }
        }

        [HttpGet("ids")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ListarIdsFavoritos()
        {
            try
            {
                var id_usuario = User.ObtenerIdUsuario();
                if (!id_usuario.HasValue)
                {
                    return StatusCode(401, "401: No se pudo verificar la identidad desde el token.");
                }

                var ids = await _favorito_repository.GetIdsInmueblesFavoritosAsync(id_usuario.Value);
                return Ok(ids);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"500 Error Interno: {ex.Message}");
            }
        }

        [HttpPost("{idInmueble}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> AgregarFavorito(int idInmueble)
        {
            try
            {
                if (idInmueble <= 0)
                {
                    return StatusCode(400, "400: El ID del inmueble no es válido.");
                }

                var id_usuario = User.ObtenerIdUsuario();
                if (!id_usuario.HasValue)
                {
                    return StatusCode(401, "401: No se pudo verificar la identidad desde el token.");
                }

                var inmueble = await _inmueble_repository.GetInmuebleById(idInmueble);
                if (inmueble == null || !inmueble.Activo)
                {
                    return StatusCode(404, $"404: El inmueble con ID {idInmueble} no existe.");
                }

                if (await _favorito_repository.ExisteFavoritoAsync(id_usuario.Value, idInmueble))
                {
                    return StatusCode(409, "409: El inmueble ya se encuentra en tus favoritos.");
                }

                var agregado = await _favorito_repository.AgregarFavoritoAsync(id_usuario.Value, idInmueble);
                if (!agregado)
                {
                    return StatusCode(409, "409: El inmueble ya se encuentra en tus favoritos.");
                }

                return StatusCode(200, new
                {
                    idUsuario = id_usuario.Value,
                    idInmueble,
                    message = "Inmueble agregado a favoritos."
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"500 Error Interno: {ex.Message}");
            }
        }

        [HttpDelete("{idInmueble}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> EliminarFavorito(int idInmueble)
        {
            try
            {
                if (idInmueble <= 0)
                {
                    return StatusCode(400, "400: El ID del inmueble no es válido.");
                }

                var id_usuario = User.ObtenerIdUsuario();
                if (!id_usuario.HasValue)
                {
                    return StatusCode(401, "401: No se pudo verificar la identidad desde el token.");
                }

                var eliminado = await _favorito_repository.EliminarFavoritoAsync(id_usuario.Value, idInmueble);
                if (!eliminado)
                {
                    return StatusCode(404, $"404: El inmueble con ID {idInmueble} no está en tus favoritos.");
                }

                return StatusCode(200, true);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"500 Error Interno: {ex.Message}");
            }
        }

        [HttpGet("inmueble/{idInmueble}/contador")]
        [AllowAnonymous]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ContarFavoritos(int idInmueble)
        {
            try
            {
                if (idInmueble <= 0)
                {
                    return StatusCode(400, "400: El ID del inmueble no es válido.");
                }

                var total = await _favorito_repository.ContarFavoritosInmuebleAsync(idInmueble);
                return Ok(new { idInmueble, totalFavoritos = total });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"500 Error Interno: {ex.Message}");
            }
        }
    }
}
