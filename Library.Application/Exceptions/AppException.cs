namespace Library.Application.Exceptions;

/// <summary>
/// Base exception for application workflow and business-rule failures.
/// HTTP status mapping belongs in Library.Api middleware/controllers.
/// </summary>
public class AppException : Exception
{
    public AppException(string message) : base(message)
    {
    }

    public AppException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
