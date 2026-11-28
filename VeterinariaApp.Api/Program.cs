using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using VeterinariaApp.Datos;
using VeterinariaApp.Datos.Repositories;
using VeterinariaApp.Negocio;
using VeterinariaApp.Negocio.Services;

var builder = WebApplication.CreateBuilder(args);

// 1. Puerto dinámico para Render / Contenedores
var puertoNube = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(puertoNube))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{puertoNube}");
}

// 2. Controladores y Swagger (Compatible con Microsoft.OpenApi v3 / .NET 11)
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "VeterinariaApp API", Version = "v1" });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Pega solo el token JWT (sin la palabra Bearer)."
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});

// 3. Base de Datos (Fail-Fast si falta la cadena de conexión)
var proveedorBd = builder.Configuration["Database:Provider"] ?? "SqlServer";
var cadena = builder.Configuration.GetConnectionString("VeterinariaConnection")
    ?? throw new InvalidOperationException("Falta la cadena de conexión 'VeterinariaConnection'.");

if (proveedorBd.Equals("Postgres", StringComparison.OrdinalIgnoreCase))
{
    AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
    builder.Services.AddDbContext<VeterinariaContext>(options => options.UseNpgsql(cadena));
}
else
{
    builder.Services.AddDbContext<VeterinariaContext>(options => options.UseSqlServer(cadena));
}

// 4. Inyección de Dependencias (Repositorios, Servicios y AutoMapper)
builder.Services.AddScoped<IPropietarioRepository, PropietarioRepository>();
builder.Services.AddScoped<IMascotaRepository, MascotaRepository>();
builder.Services.AddScoped<IUsuarioRepositorio, UsuarioRepositorio>();

builder.Services.AddScoped<IPropietarioService, PropietarioService>();
builder.Services.AddScoped<IMascotaService, MascotaService>();
builder.Services.AddScoped<IAuthServicio, AuthServicio>();

builder.Services.AddAutoMapper(cfg => cfg.AddProfile<MappingProfile>());

// 5. Configuración y Validación de JWT
var jwtSection = builder.Configuration.GetSection(JwtOpciones.Seccion);
builder.Services.Configure<JwtOpciones>(jwtSection);

var jwt = jwtSection.Get<JwtOpciones>()
          ?? throw new InvalidOperationException("Falta la sección 'Jwt' en la configuración.");

if (string.IsNullOrWhiteSpace(jwt.Clave) || Encoding.UTF8.GetByteCount(jwt.Clave) < 32)
{
    throw new InvalidOperationException(
        "Jwt:Clave no está configurada o tiene menos de 32 bytes. " +
        "Configúrala con: dotnet user-secrets set \"Jwt:Clave\" \"<clave de 32+ caracteres>\" --project VeterinariaApp.Api");
}

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Emisor,
            ValidateAudience = true,
            ValidAudience = jwt.Audiencia,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Clave)),
            ClockSkew = TimeSpan.Zero,
            NameClaimType = "email",
            RoleClaimType = "role"
        };
    });

builder.Services.AddAuthorization();

// 6. CORS y Headers de Proxy Inverso (Render)
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod());
});

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

var app = builder.Build();

// Pipeline HTTP
app.UseForwardedHeaders();

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "VeterinariaApp API v1");
});

// En Render el TLS termina en el balanceador; redirigir a HTTPS dentro del contenedor puede causar bucles.
if (app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseCors();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();