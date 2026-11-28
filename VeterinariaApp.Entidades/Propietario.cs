namespace VeterinariaApp.Entidades;

public partial class Propietario
{
    public int Id { get; set; }

    public string Nombre { get; set; } = string.Empty;

    public string Apellido { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string? Telefono { get; set; }

    public string? Direccion { get; set; }

    public virtual ICollection<Mascota> Mascotas { get; init; } = [];

    // Propiedad de conveniencia (no se mapea a columna en la BD)
    public string NombreCompleto => $"{Nombre} {Apellido}".Trim();
}