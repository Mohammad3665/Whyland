namespace Whyland.Application.Common.Interfaces.Services;

/// <summary>Abstraction over password hashing so the Application layer never depends on a concrete hashing implementation. Passwords must never be stored in plaintext.</summary>
public interface IPasswordHashService
{
    /// <summary>Hashes a plaintext password for storage.</summary>
    /// <param name="password">The password.</param>
    /// <returns>The resulting text.</returns>
    string Hash(string password);

    /// <summary>Verifies a plaintext candidate password against a stored hash.</summary>
    /// <param name="password">The password.</param>
    /// <param name="passwordHash">The password hash.</param>
    /// <returns>True when the condition holds.</returns>
    bool Verify(string password, string passwordHash);
}
