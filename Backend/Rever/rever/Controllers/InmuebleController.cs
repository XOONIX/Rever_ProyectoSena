using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using rever.Dtos;
using rever.Models;
using rever.Repositories;
using rever.Repositories.Interfaces;
using System;
using System.Threading.Tasks;
using TuProyecto.DTOs;

namespace rever.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "1,2")]
    public class InmuebleController : ControllerBase
    {
        private readonly IInmuebleRepository _inmueble_repository;
        private readonly IFavoritoRepository? _favorito_repository;

        public InmuebleController(IInmuebleRepository repository, IFavoritoRepository? favorito_repository = null)
        {
            _inmueble_repository = repository;
            _favorito_repository = favorito_repository;
        }

        [HttpGet("listar")]
        [AllowAnonymous]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ListarInmueble()
        {
            try
            {
                var response = await _inmueble_repository.GetInmueble();
                if (response == null)
                {
                    return StatusCode(404, "404: No se encontraron inmuebles registrados.");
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
        public async Task<IActionResult> ObtenerInmueble(int id)
        {
            try
            {
                if (id <= 0)
                {
                    return StatusCode(400, "400: El ID proporcionado no es válido.");
                }

                var response = await _inmueble_repository.GetInmuebleById(id);
                if (response == null)
                {
                    return StatusCode(404, $"404: No se encontró el inmueble con ID {id}.");
                }
                return StatusCode(200, response);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"500 Error Interno: {ex.Message}");
            }
        }

        [HttpGet("{id}/Detalle")]
        [AllowAnonymous]
        public async Task<IActionResult> ObtenerDetalleInmueble(int id)
        {
            if (id <= 0)
            {
                return StatusCode(400, "400: El ID proporcionado no es válido.");
            }

            var detalle = await _inmueble_repository.GetDetalleAsync(id);
            if (detalle == null)
            {
                return StatusCode(404, $"404: No se encontró el inmueble con ID {id}.");
            }

            var id_usuario = obtener_id_usuario_token();
            if (id_usuario.HasValue && _favorito_repository != null)
            {
                detalle.EsFavorito = await _favorito_repository.ExisteFavoritoAsync(id_usuario.Value, id);
            }

            return Ok(detalle);
        }

        [HttpPost]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> CrearInmueble([FromBody] Inmueble inmueble)
        {
            try
            {
                if (inmueble == null)
                {
                    return StatusCode(400, "400: Los datos del inmueble no pueden ser nulos.");
                }

                // 1. Obtener el ID del usuario autenticado desde el token de forma segura
                var id_usuario_token = obtener_id_usuario_token();

                if (!id_usuario_token.HasValue)
                {
                    return StatusCode(401, "401: No se pudo verificar la identidad desde el token.");
                }

                // 2. Asignar de forma segura el valor entero extraído (.Value)
                inmueble.IdUsuario = id_usuario_token.Value;

                // 3. Crear el inmueble a través del repositorio
                var response = await _inmueble_repository.PostInmueble(inmueble);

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
        public async Task<IActionResult> ActualizarInmueble([FromBody] Inmueble inmueble)
        {
            try
            {
                if (inmueble == null || inmueble.IdInmueble <= 0)
                {
                    return StatusCode(400, "400: Los datos para actualizar o el ID no son válidos.");
                }

                var exist = await _inmueble_repository.GetInmuebleById(inmueble.IdInmueble);
                if (exist == null)
                {
                    return StatusCode(404, $"404: No se puede actualizar. El inmueble con ID {inmueble.IdInmueble} no existe.");
                }

                if (!es_dueno_o_admin(exist.IdUsuario))
                {
                    return StatusCode(403, "403: No puedes modificar un inmueble que no te pertenece.");
                }

                exist.Titulo = inmueble.Titulo;
                exist.Descripcion = inmueble.Descripcion;
                exist.Precio = inmueble.Precio;
                exist.IdTipo = inmueble.IdTipo;
                exist.IdModo = inmueble.IdModo;
                exist.Direccion = inmueble.Direccion;
                exist.IdLocalidad = inmueble.IdLocalidad;
                exist.Habitaciones = inmueble.Habitaciones;
                exist.Baños = inmueble.Baños;
                exist.MetrosCuadrados = inmueble.MetrosCuadrados;
                exist.Estrato = inmueble.Estrato;
                exist.Pisos = inmueble.Pisos;
                exist.Latitud = inmueble.Latitud;
                exist.Longitud = inmueble.Longitud;
                if (User.EsAdministrador() || User.IsInRole("administrador") || User.IsInRole("Admin"))
                {
                    exist.IdEstado = inmueble.IdEstado;
                }
                // IdUsuario NO se actualiza aquí — el dueño de un inmueble no debería
                // poder "regalárselo" a otro usuario cambiando este campo desde el formulario.

                var response = await _inmueble_repository.PutInmueble(exist);
                return StatusCode(200, response);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"500 Error Interno: {ex.Message}");
            }
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "1,2")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> EliminarInmueble(int id)
        {
            try
            {
                if (id <= 0)
                {
                    return StatusCode(400, "400: Los datos para eliminar o el ID no son válidos.");
                }

                var exist = await _inmueble_repository.GetInmuebleById(id);
                if (exist == null)
                {
                    return StatusCode(404, $"404: No se puede eliminar. El inmueble con ID {id} no existe.");
                }

                if (!es_dueno_o_admin(exist.IdUsuario))
                {
                    return StatusCode(403, "403: No puedes eliminar un inmueble que no te pertenece.");
                }

                var response = await _inmueble_repository.DeleteInmueble(exist);
                return StatusCode(200, response);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"500 Error Interno: {ex.Message}");
            }
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetAll()
        {
            var inmuebles = (await _inmueble_repository.GetListadoAsync()).ToList();

            var id_usuario = obtener_id_usuario_token();
            if (id_usuario.HasValue && _favorito_repository != null && inmuebles.Count > 0)
            {
                var ids_favoritos = await _favorito_repository.GetIdsInmueblesFavoritosAsync(id_usuario.Value);
                foreach (var item in inmuebles)
                {
                    item.EsFavorito = ids_favoritos.Contains(item.IdInmueble);
                }
            }

            return Ok(inmuebles);
        }

        [HttpGet("admin")]
        [Authorize(Roles = "1")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ListarInmueblesAdmin()
        {
            try
            {
                var inmuebles = await _inmueble_repository.GetListadoAdminAsync();
                return Ok(inmuebles);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"500 Error Interno: {ex.Message}");
            }
        }

        [HttpGet("mis-inmuebles")]
        [Authorize(Roles = "1,2")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ListarMisInmuebles()
        {
            try
            {
                var id_usuario = obtener_id_usuario_token();
                if (!id_usuario.HasValue)
                {
                    return StatusCode(401, "401: No se pudo verificar la identidad desde el token.");
                }

                var inmuebles = await _inmueble_repository.GetListadoVendedorAsync(id_usuario.Value);
                return Ok(inmuebles);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"500 Error Interno: {ex.Message}");
            }
        }

        [HttpPatch("{id}/estado")]
        [Authorize(Roles = "1")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ActualizarEstadoInmueble(int id, [FromBody] ActualizarEstadoInmuebleDto dto)
        {
            try
            {
                if (id <= 0 || dto == null || dto.IdEstado <= 0)
                {
                    return StatusCode(400, "400: El ID del inmueble o del estado no es válido.");
                }

                var actualizado = string.IsNullOrWhiteSpace(dto.ObservacionRechazo)
                    ? await _inmueble_repository.ActualizarEstadoAsync(id, dto.IdEstado)
                    : await _inmueble_repository.ActualizarEstadoConObservacionAsync(id, dto.IdEstado, dto.ObservacionRechazo);
                if (!actualizado)
                {
                    return StatusCode(404, $"404: No se encontró el inmueble con ID {id}.");
                }

                return Ok(new { idInmueble = id, idEstado = dto.IdEstado, observacionRechazo = dto.ObservacionRechazo });
            }
            catch (ArgumentException ex)
            {
                return StatusCode(400, $"400: {ex.Message}");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"500 Error Interno: {ex.Message}");
            }
        }

        private int? obtener_id_usuario_token()
        {
            return User.ObtenerIdUsuario();
        }

        private bool es_dueno_o_admin(int id_dueno_del_recurso)
        {
            var id_usuario_token = obtener_id_usuario_token();

            if (!id_usuario_token.HasValue)
            {
                return false;
            }

            var es_admin = User.EsAdministrador() || User.IsInRole("administrador") || User.IsInRole("Admin");

            return id_dueno_del_recurso == id_usuario_token.Value || es_admin;
        }

        [HttpPost("completo")]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> CrearInmuebleCompleto([FromBody] CrearInmuebleDto dto)
        {
            try
            {
                // [ApiController] ya responde 400 si fallan los DataAnnotations del DTO

                var id_usuario_token = obtener_id_usuario_token();
                if (!id_usuario_token.HasValue)
                {
                    return StatusCode(401, "401: No se pudo verificar la identidad desde el token.");
                }

                var response = await _inmueble_repository.PostInmuebleCompleto(dto, id_usuario_token.Value);
                if (response == null)
                {
                    return StatusCode(500, "500: Error interno al intentar crear el recurso.");
                }

                return CreatedAtAction(
                    nameof(ObtenerInmueble),
                    new { id = response.IdInmueble },
                    new { idInmueble = response.IdInmueble, mensaje = "Inmueble creado correctamente." });
            }
            catch (ArgumentException ex)
            {
                return StatusCode(400, $"400: {ex.Message}");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"500 Error Interno: {ex.Message}");
            }
        }
    }
}