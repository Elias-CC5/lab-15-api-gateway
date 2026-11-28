using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinariaApp.Entidades.Dtos;
using VeterinariaApp.Negocio.Exceptions;
using VeterinariaApp.Negocio.Services;

namespace VeterinariaApp.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
[Produces("application/json")]
public class MascotasController : ControllerBase
{
    private readonly IMascotaService _mascotaService;

    public MascotasController(IMascotaService mascotaService)
    {
        _mascotaService = mascotaService ?? throw new ArgumentNullException(nameof(mascotaService));
    }

    // GET api/mascotas/especies (Público)
    [AllowAnonymous]
    [HttpGet("especies")]
    [ProducesResponseType(typeof(IEnumerable<string>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<string>>> ObtenerEspecies()
    {
        var especies = await _mascotaService.ObtenerEspeciesAsync();
        return Ok(especies);
    }

    // GET api/mascotas?especie=perro
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<MascotaDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<MascotaDto>>> ObtenerTodos([FromQuery] string? especie)
    {
        var mascotas = await _mascotaService.ObtenerTodosAsync(especie);
        return Ok(mascotas);
    }

    // GET api/mascotas/5
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(MascotaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MascotaDto>> ObtenerPorId(int id)
    {
        var mascota = await _mascotaService.ObtenerPorIdAsync(id);
        return mascota is null
            ? NotFound(new { mensaje = $"No existe una mascota con id {id}." })
            : Ok(mascota);
    }

    // POST api/mascotas
    [Authorize(Roles = "Recepcionista,Veterinario")]
    [HttpPost]
    [ProducesResponseType(typeof(MascotaDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MascotaDto>> Crear([FromBody] MascotaCrearDto dto)
    {
        try
        {
            var creada = await _mascotaService.CrearAsync(dto);
            return CreatedAtAction(nameof(ObtenerPorId), new { id = creada.Id }, creada);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { mensaje = ex.Message });
        }
        catch (ReglaNegocioException ex)
        {
            return Conflict(new { mensaje = ex.Message });
        }
    }

    // PUT api/mascotas/5
    [Authorize(Roles = "Recepcionista,Veterinario")]
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Actualizar(int id, [FromBody] MascotaActualizarDto dto)
    {
        try
        {
            var actualizada = await _mascotaService.ActualizarAsync(id, dto);
            return actualizada
                ? NoContent()
                : NotFound(new { mensaje = $"No existe una mascota con id {id}." });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { mensaje = ex.Message });
        }
        catch (ReglaNegocioException ex)
        {
            return Conflict(new { mensaje = ex.Message });
        }
    }

    // DELETE api/mascotas/5
    [Authorize(Roles = "Veterinario")]
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Eliminar(int id)
    {
        var eliminada = await _mascotaService.EliminarAsync(id);
        return eliminada
            ? NoContent()
            : NotFound(new { mensaje = $"No existe una mascota con id {id}." });
    }
}