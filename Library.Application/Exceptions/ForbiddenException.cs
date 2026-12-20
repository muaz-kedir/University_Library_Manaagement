namespace Library.Application.Exceptions;

/// <summary>
/// Thrown when an authenticated caller lacks permission for an action (mapped to HTTP 403).
/// </summary>
public sealed class ForbiddenException : AppException
{
    public ForbiddenException(string message) : base(message)
    {
    }
}
