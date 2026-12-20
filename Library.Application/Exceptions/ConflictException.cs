namespace Library.Application.Exceptions;

/// <summary>
/// Thrown when an operation conflicts with current state or uniqueness rules (mapped to HTTP 409).
/// </summary>
public sealed class ConflictException : AppException
{
    public ConflictException(string message) : base(message)
    {
    }
}
