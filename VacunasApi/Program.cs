using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// 1. Puerto dinámico para Render / Contenedores
var port = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(port))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
}

// 2. Validación Fail-Fast de toda la configuración JWT
var clave = builder.Configuration["Jwt:Clave"];
var emisor = builder.Configuration["Jwt:Emisor"];
var audiencia = builder.Configuration["Jwt:Audiencia"];

if (string.IsNullOrWhiteSpace(clave) || Encoding.UTF8.GetByteCount(clave) < 32)
{
    throw new InvalidOperationException("Jwt:Clave no está configurada o tiene menos de 32 bytes.");
}

if (string.IsNullOrWhiteSpace(emisor) || string.IsNullOrWhiteSpace(audiencia))
{
    throw new InvalidOperationException("Falta configurar Jwt:Emisor o Jwt:Audiencia.");
}

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = emisor,
            ValidateAudience = true,
            ValidAudience = audiencia,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(clave)),
            ClockSkew = TimeSpan.Zero,
            NameClaimType = "email",
            RoleClaimType = "role"
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

// 3. Catálogo en memoria indexado por Id (búsqueda O(1) y solo lectura)
var catalogoVacunas = new Vacuna[]
{
    new(1, "Antirrábica", "Perro", 12, "Obligatoria. Protege contra la rabia."),
    new(2, "Séxtuple (DHPPI+L)", "Perro", 12, "Moquillo, hepatitis, parvovirus, parainfluenza y leptospirosis."),
    new(3, "Bordetella (tos de las perreras)", "Perro", 12, "Recomendada para perros que van a guarderías."),
    new(4, "Triple felina", "Gato", 12, "Panleucopenia, calicivirus y rinotraqueítis."),
    new(5, "Leucemia felina", "Gato", 12, "Recomendada para gatos con acceso al exterior."),
    new(6, "Antirrábica felina", "Gato", 12, "Protege contra la rabia.")
};

var vacunasPorId = catalogoVacunas.ToDictionary(v => v.Id);

// 4. Endpoints protegidos
var grupo = app.MapGroup("/api/vacunas").RequireAuthorization();

// GET /api/vacunas?especie=perro -> lista filtrada
grupo.MapGet("/", (string? especie) =>
{
    if (string.IsNullOrWhiteSpace(especie))
    {
        return Results.Ok(catalogoVacunas);
    }

    var especieLimpia = especie.Trim();
    var filtradas = catalogoVacunas.Where(v =>
        string.Compare(v.Especie, especieLimpia, CultureInfo.InvariantCulture, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) == 0);

    return Results.Ok(filtradas);
});

// GET /api/vacunas/{id} -> por id (404 si no existe)
grupo.MapGet("/{id:int}", (int id) =>
    vacunasPorId.TryGetValue(id, out var vacuna)
        ? Results.Ok(vacuna)
        : Results.NotFound(new { mensaje = $"No existe una vacuna con id {id}." }));

// 5. Health Check público para Render / Gateway
app.MapGet("/", () => Results.Ok(new { servicio = "VacunasApi", estado = "ok" }));
app.MapGet("/health", () => Results.Ok(new { estado = "Healthy" }));

app.Run();

public record Vacuna(int Id, string Nombre, string Especie, int RefuerzoMeses, string Descripcion);