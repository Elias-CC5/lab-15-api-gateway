namespace VeterinariaApp.Negocio.Exceptions;

/// <summary>
/// Excepción lanzada cuando se infringe una regla de negocio del dominio.
/// Se traduce habitualmente a una respuesta HTTP 409 Conflict en la capa de presentación.
/// </summary>
public sealed class ReglaNegocioException : Exception
{
    public ReglaNegocioException()
    {
    }

    public ReglaNegocioException(string message)
        : base(message)
    {
    }

    public ReglaNegocioException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}