namespace Site_Api_V2.Application.Interfaces;

/// <summary>Provides password hashing and constant-time verification.</summary>
public interface IPasswordHasher
{
    /// <summary>Hashes a plaintext password using PBKDF2-SHA256.</summary>
    string HashPassword(string password);

    /// <summary>Verifies a plaintext password against a stored hash using constant-time comparison.</summary>
    bool VerifyPassword(string password, string storedHash);

    /// <summary>Returns true when a stored hash uses an older format/iteration count and should be upgraded.</summary>
    bool NeedsRehash(string storedHash);
}
