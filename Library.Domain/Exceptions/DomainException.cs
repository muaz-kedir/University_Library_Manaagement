namespace Library.Domain.Exceptions;

/// <summary>
/// Base exception for domain-invariant violations enforced by domain entities or rules.
/// </summary>
public class DomainException : Exception
{
    public DomainException(string message) : base(message)
    {
    }

    public DomainException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
