namespace Library.Application.Interfaces;

/// <summary>
/// Abstraction for secure staff password hashing and verification (BCrypt implementation in Infrastructure).
/// </summary>
public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string passwordHash);
}
