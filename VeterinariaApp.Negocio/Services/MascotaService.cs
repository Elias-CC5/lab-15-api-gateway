using AutoMapper;
using VeterinariaApp.Datos.Repositories;
using VeterinariaApp.Entidades;
using VeterinariaApp.Entidades.Dtos;
using VeterinariaApp.Negocio.Exceptions;

namespace VeterinariaApp.Negocio.Services;

public class MascotaService : IMascotaService
{
    private readonly IMascotaRepository _mascotaRepository;
    private readonly IPropietarioRepository _propietarioRepository;
    private readonly IMapper _mapper;

    public MascotaService(
        IMascotaRepository mascotaRepository,
        IPropietarioRepository propietarioRepository,
        IMapper mapper)
    {
        _mascotaRepository = mascotaRepository ?? throw new ArgumentNullException(nameof(mascotaRepository));
        _propietarioRepository = propietarioRepository ?? throw new ArgumentNullException(nameof(propietarioRepository));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }

    public async Task<IEnumerable<MascotaDto>> ObtenerTodosAsync(string? especie = null)
    {
        var especieNormalizada = string.IsNullOrWhiteSpace(especie) ? null : especie.Trim();
        var mascotas = await _mascotaRepository.ObtenerTodosAsync(especieNormalizada);
        return _mapper.Map<IEnumerable<MascotaDto>>(mascotas);
    }

    public async Task<IEnumerable<string>> ObtenerEspeciesAsync()
        => await _mascotaRepository.ObtenerEspeciesAsync();

    public async Task<IEnumerable<MascotaDto>> ObtenerPorPropietarioAsync(int propietarioId)
    {
        var mascotas = await _mascotaRepository.ObtenerPorPropietarioAsync(propietarioId);
        return _mapper.Map<IEnumerable<MascotaDto>>(mascotas);
    }

    public async Task<MascotaDto?> ObtenerPorIdAsync(int id)
    {
        var mascota = await _mascotaRepository.ObtenerPorIdAsync(id);
        return mascota is null ? null : _mapper.Map<MascotaDto>(mascota);
    }

    public async Task<MascotaDto> CrearAsync(MascotaCrearDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        var nombreNormalizado = dto.Nombre?.Trim() ?? string.Empty;
        var propietario = await ValidarPropietarioYNombreUnicoAsync(dto.PropietarioId, nombreNormalizado);

        var mascota = _mapper.Map<Mascota>(dto);
        mascota.Nombre = nombreNormalizado;

        var creada = await _mascotaRepository.CrearAsync(mascota);
        creada.Propietario = propietario;

        return _mapper.Map<MascotaDto>(creada);
    }

    public async Task<bool> ActualizarAsync(int id, MascotaActualizarDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        if (!dto.PropietarioId.HasValue)
        {
            throw new ReglaNegocioException("Debe indicar un propietario válido.");
        }

        var mascota = await _mascotaRepository.ObtenerPorIdAsync(id);
        if (mascota is null)
        {
            return false;
        }

        var propietarioId = dto.PropietarioId.Value;
        var nombreNormalizado = dto.Nombre?.Trim() ?? string.Empty;

        await ValidarPropietarioYNombreUnicoAsync(propietarioId, nombreNormalizado, id);

        // Si cambió de propietario, limpiamos la referencia de navegación para que EF Core
        // actualice limpiamente usando únicamente la clave foránea (PropietarioId)
        if (mascota.PropietarioId != propietarioId)
        {
            mascota.Propietario = null!;
        }

        _mapper.Map(dto, mascota);
        mascota.Nombre = nombreNormalizado;

        await _mascotaRepository.ActualizarAsync(mascota);
        return true;
    }

    public async Task<bool> EliminarAsync(int id)
    {
        var mascota = await _mascotaRepository.ObtenerPorIdAsync(id);
        if (mascota is null)
        {
            return false;
        }

        await _mascotaRepository.EliminarAsync(mascota);
        return true;
    }

    private async Task<Propietario> ValidarPropietarioYNombreUnicoAsync(
        int propietarioId,
        string nombreMascota,
        int? mascotaIdExcluir = null)
    {
        var propietario = await _propietarioRepository.ObtenerPorIdAsync(propietarioId)
            ?? throw new KeyNotFoundException($"No existe un propietario con id {propietarioId}.");

        var existeNombre = mascotaIdExcluir.HasValue
            ? await _mascotaRepository.ExisteNombreParaPropietarioAsync(propietarioId, nombreMascota, mascotaIdExcluir.Value)
            : await _mascotaRepository.ExisteNombreParaPropietarioAsync(propietarioId, nombreMascota);

        if (existeNombre)
        {
            throw new ReglaNegocioException(
                $"El propietario '{propietario.Nombre} {propietario.Apellido}' ya tiene una mascota llamada '{nombreMascota}'.");
        }

        return propietario;
    }
}