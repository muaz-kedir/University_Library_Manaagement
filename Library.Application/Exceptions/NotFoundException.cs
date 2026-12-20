namespace Library.Application.Exceptions;

/// <summary>
/// Thrown when a requested entity or resource cannot be found (mapped to HTTP 404).
/// </summary>
public sealed class NotFoundException : AppException
{
    public NotFoundException(string message) : base(message)
    {
    }
}
