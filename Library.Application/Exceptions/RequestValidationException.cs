namespace Library.Application.Exceptions;

/// <summary>
/// Thrown when request validation fails (mapped to HTTP 400 ValidationProblemDetails).
/// </summary>
public sealed class RequestValidationException : AppException
{
    public IDictionary<string, string[]> Errors { get; }

    public RequestValidationException(IDictionary<string, string[]> errors, string message = "One or more validation errors occurred.")
        : base(message)
    {
        Errors = errors;
    }

    public RequestValidationException(string field, string errorMessage)
        : this(new Dictionary<string, string[]> { [field] = [errorMessage] })
    {
    }
}
