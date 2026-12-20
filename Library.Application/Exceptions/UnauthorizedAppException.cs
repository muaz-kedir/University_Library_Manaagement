namespace Library.Application.Exceptions;

/// <summary>
/// Thrown when authentication fails or credentials/token are invalid (mapped to HTTP 401).
/// </summary>
public sealed class UnauthorizedAppException : AppException
{
    public UnauthorizedAppException(string message) : base(message)
    {
    }
}
