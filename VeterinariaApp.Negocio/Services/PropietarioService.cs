using AutoMapper;
using VeterinariaApp.Datos.Repositories;
using VeterinariaApp.Entidades;
using VeterinariaApp.Entidades.Dtos;
using VeterinariaApp.Negocio.Exceptions;

namespace VeterinariaApp.Negocio.Services;

public class PropietarioService : IPropietarioService
{
    private readonly IPropietarioRepository _propietarioRepository;
    private readonly IMapper _mapper;

    public PropietarioService(IPropietarioRepository propietarioRepository, IMapper mapper)
    {
        _propietarioRepository = propietarioRepository ?? throw new ArgumentNullException(nameof(propietarioRepository));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }

    public async Task<IEnumerable<PropietarioDto>> ObtenerTodosAsync(string? nombre = null)
    {
        var nombreNormalizado = nombre?.Trim();
        var propietarios = await _propietarioRepository.ObtenerTodosAsync(nombreNormalizado);
        return _mapper.Map<IEnumerable<PropietarioDto>>(propietarios);
    }

    public async Task<PropietarioDto?> ObtenerPorIdAsync(int id)
    {
        var propietario = await _propietarioRepository.ObtenerPorIdAsync(id);
        return propietario is null ? null : _mapper.Map<PropietarioDto>(propietario);
    }

    public async Task<PropietarioDto> CrearAsync(PropietarioCrearDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        var emailNormalizado = NormalizarEmail(dto.Email);
        await ValidarEmailUnicoAsync(emailNormalizado);

        var propietario = _mapper.Map<Propietario>(dto);
        propietario.Email = emailNormalizado;

        var creado = await _propietarioRepository.CrearAsync(propietario);
        return _mapper.Map<PropietarioDto>(creado);
    }

    public async Task<bool> ActualizarAsync(int id, PropietarioActualizarDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        // No necesitamos cargar las mascotas solo para actualizar los datos del propietario
        var propietario = await _propietarioRepository.ObtenerPorIdAsync(id);
        if (propietario is null)
        {
            return false;
        }

        var emailNormalizado = NormalizarEmail(dto.Email);

        // Solo consultamos a la BD si realmente cambió el correo
        if (!string.Equals(propietario.Email, emailNormalizado, StringComparison.OrdinalIgnoreCase))
        {
            await ValidarEmailUnicoAsync(emailNormalizado);
        }

        _mapper.Map(dto, propietario);
        propietario.Email = emailNormalizado;

        await _propietarioRepository.ActualizarAsync(propietario);
        return true;
    }

    public async Task<bool> EliminarAsync(int id)
    {
        var propietario = await _propietarioRepository.ObtenerPorIdConMascotasAsync(id);
        if (propietario is null)
        {
            return false;
        }

        // Regla de negocio 2: no se puede eliminar un propietario que todavía tiene mascotas registradas.
        if (propietario.Mascotas.Count > 0)
        {
            throw new ReglaNegocioException(
                $"No se puede eliminar al propietario '{propietario.Nombre} {propietario.Apellido}' " +
                "porque tiene mascotas registradas. Elimínalas primero.");
        }

        await _propietarioRepository.EliminarAsync(propietario);
        return true;
    }

    private async Task ValidarEmailUnicoAsync(string emailNormalizado)
    {
        if (await _propietarioRepository.ExisteEmailAsync(emailNormalizado))
        {
            throw new ReglaNegocioException($"Ya existe un propietario registrado con el correo '{emailNormalizado}'.");
        }
    }

    private static string NormalizarEmail(string email) => email.Trim().ToLowerInvariant();
}