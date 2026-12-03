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
    [Authorize (Roles = "1")]
    public class ModoTransaccionController : ControllerBase
    {
        private readonly IModoTransaccionRepository _modo_transaccion_repository;

        public ModoTransaccionController(IModoTransaccionRepository repository)
        {
            _modo_transaccion_repository = repository;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetAll()
        {
            var modos = await _modo_transaccion_repository.GetAllAsync();
            return Ok(modos);
        }

        [HttpGet("{id}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetById(int id)
        {
            var modo = await _modo_transaccion_repository.GetByIdAsync(id);
            if (modo == null) return NotFound();
            return Ok(modo);
        }

        [HttpPost]
        public async Task<IActionResult> Create(ModoTransaccion modo)
        {
            var creado = await _modo_transaccion_repository.CreateAsync(modo);
            return CreatedAtAction(nameof(GetById), new { id = creado.IdModo }, creado);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, ModoTransaccion modo)
        {
            if (id != modo.IdModo) return BadRequest();
            var actualizado = await _modo_transaccion_repository.UpdateAsync(modo);
            return Ok(actualizado);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var eliminado = await _modo_transaccion_repository.DeleteAsync(id);
            if (!eliminado) return NotFound();
            return NoContent();
        }
    }
}