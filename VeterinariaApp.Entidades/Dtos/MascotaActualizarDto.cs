using System.ComponentModel.DataAnnotations;

namespace VeterinariaApp.Entidades.Dtos;

public class MascotaActualizarDto : IValidatableObject
{
    [Required(ErrorMessage = "El nombre de la mascota es obligatorio.")]
    [StringLength(60, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 60 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "La especie es obligatoria.")]
    [StringLength(40, MinimumLength = 2, ErrorMessage = "La especie debe tener entre 2 y 40 caracteres.")]
    public string Especie { get; set; } = string.Empty;

    [StringLength(40, ErrorMessage = "La raza no puede superar los 40 caracteres.")]
    public string? Raza { get; set; }

    [Required(ErrorMessage = "La fecha de nacimiento es obligatoria.")]
    public DateTime? FechaNacimiento { get; set; }

    [Required(ErrorMessage = "El peso es obligatorio.")]
    [Range(0.1, 200.0, ErrorMessage = "El peso debe estar entre 0.1 kg y 200 kg.")]
    public decimal? Peso { get; set; }

    [Required(ErrorMessage = "El propietario es obligatorio.")]
    [Range(1, int.MaxValue, ErrorMessage = "Debe indicar un PropietarioId válido.")]
    public int? PropietarioId { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (FechaNacimiento.HasValue && FechaNacimiento.Value.Date > DateTime.UtcNow.Date)
        {
            yield return new ValidationResult(
                "La fecha de nacimiento no puede ser una fecha futura.",
                new[] { nameof(FechaNacimiento) });
        }
    }
}