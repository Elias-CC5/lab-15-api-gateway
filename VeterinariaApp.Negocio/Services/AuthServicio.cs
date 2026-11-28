using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using VeterinariaApp.Datos.Repositories;
using VeterinariaApp.Entidades;
using VeterinariaApp.Entidades.Dtos;
using VeterinariaApp.Negocio.Exceptions;

namespace VeterinariaApp.Negocio.Services;

public class AuthServicio : IAuthServicio
{
    // Rol que el servidor asigna a todo registro público (mínimo privilegio).
    public const string RolPorDefecto = "Recepcionista";

    // Hash dummy generado con la misma librería BCrypt para evitar Timing Attacks sin riesgo de SaltParseException
    private static readonly string DummyHash = BCrypt.Net.BCrypt.HashPassword("ClaveDummySegura#2026");

    private readonly IUsuarioRepositorio _usuarioRepositorio;
    private readonly JwtOpciones _jwt;
    private readonly SymmetricSecurityKey _claveSimetrica;

    public AuthServicio(IUsuarioRepositorio usuarioRepositorio, IOptions<JwtOpciones> jwt)
    {
        _usuarioRepositorio = usuarioRepositorio ?? throw new ArgumentNullException(nameof(usuarioRepositorio));
        _jwt = jwt?.Value ?? throw new ArgumentNullException(nameof(jwt));

        if (string.IsNullOrWhiteSpace(_jwt.Clave) || Encoding.UTF8.GetByteCount(_jwt.Clave) < 32)
        {
            throw new InvalidOperationException("La clave JWT debe tener al menos 32 bytes (256 bits) para HmacSha256.");
        }

        _claveSimetrica = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Clave));
    }

    public async Task RegistrarAsync(RegistroDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);
        var correo = NormalizarCorreo(dto.Correo);

        if (await _usuarioRepositorio.BuscarPorCorreoAsync(correo) is not null)
        {
            throw new ReglaNegocioException($"Ya existe un usuario registrado con el correo '{correo}'.");
        }

        var usuario = new Usuario
        {
            Correo = correo,
            ClaveHash = BCrypt.Net.BCrypt.HashPassword(dto.Clave),
            Rol = RolPorDefecto
        };

        await _usuarioRepositorio.AgregarAsync(usuario);
        await _usuarioRepositorio.GuardarAsync();
    }

    public async Task<TokenDto?> LoginAsync(LoginDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);
        var correo = NormalizarCorreo(dto.Correo);
        var usuario = await _usuarioRepositorio.BuscarPorCorreoAsync(correo);

        // Mitigación de Timing Attack: siempre ejecuta BCrypt.Verify aunque el correo no exista.
        var hashAVerificar = usuario?.ClaveHash ?? DummyHash;
        var claveValida = BCrypt.Net.BCrypt.Verify(dto.Clave, hashAVerificar);

        if (usuario is null || !claveValida)
        {
            return null;
        }

        return GenerarToken(usuario);
    }

    private TokenDto GenerarToken(Usuario usuario)
    {
        var ahora = DateTime.UtcNow;
        var expiracion = ahora.AddMinutes(_jwt.MinutosDeVida);

        // Alineado con Program.cs (MapInboundClaims = false, RoleClaimType = "role")
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, usuario.Correo),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new Claim("role", usuario.Rol)
        };

        var credenciales = new SigningCredentials(_claveSimetrica, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _jwt.Emisor,
            audience: _jwt.Audiencia,
            claims: claims,
            notBefore: ahora,
            expires: expiracion,
            signingCredentials: credenciales);

        return new TokenDto
        {
            Token = new JwtSecurityTokenHandler().WriteToken(token),
            Expiracion = expiracion
        };
    }

    private static string NormalizarCorreo(string correo) => correo.Trim().ToLowerInvariant();
}