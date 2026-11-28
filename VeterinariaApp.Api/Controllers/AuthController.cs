using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinariaApp.Entidades.Dtos;
using VeterinariaApp.Negocio.Exceptions;
using VeterinariaApp.Negocio.Services;

namespace VeterinariaApp.Api.Controllers;

[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public class AuthController : ControllerBase
{
    private readonly IAuthServicio _authServicio;

    public AuthController(IAuthServicio authServicio)
    {
        _authServicio = authServicio ?? throw new ArgumentNullException(nameof(authServicio));
    }

    // POST api/auth/registro -> 201 / 400 / 409
    [AllowAnonymous]
    [HttpPost("registro")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Registro([FromBody] RegistroDto dto)
    {
        try
        {
            await _authServicio.RegistrarAsync(dto);
            return StatusCode(StatusCodes.Status201Created, new { mensaje = "Usuario registrado correctamente." });
        }
        catch (ReglaNegocioException ex)
        {
            return Conflict(new { mensaje = ex.Message });
        }
    }

    // POST api/auth/login -> 200 / 400 / 401
    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType(typeof(TokenDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<TokenDto>> Login([FromBody] LoginDto dto)
    {
        var token = await _authServicio.LoginAsync(dto);
        if (token is null)
        {
            return Unauthorized(new { mensaje = "Credenciales inválidas." });
        }

        return Ok(token);
    }

    // GET api/auth/perfil -> 200 / 401
    [Authorize]
    [HttpGet("perfil")]
    [ProducesResponseType(typeof(PerfilDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public ActionResult<PerfilDto> Perfil()
    {
        // Soporta tanto los nombres sin remapear ("email", "role") como los estándares de ASP.NET Core
        var correo = User.FindFirst("email")?.Value ?? User.FindFirstValue(ClaimTypes.Email);
        var rol = User.FindFirst("role")?.Value ?? User.FindFirstValue(ClaimTypes.Role);

        return Ok(new PerfilDto
        {
            Correo = correo ?? string.Empty,
            Rol = rol ?? string.Empty
        });
    }
}