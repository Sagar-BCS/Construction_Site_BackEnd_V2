using System.Security.Cryptography;
using Site_Api_V2.Application.Interfaces;

namespace Site_Api_V2.Infrastructure.Auth;

/// <summary>
/// PBKDF2-SHA256 password hasher using .NET 10 static <see cref="Rfc2898DeriveBytes.Pbkdf2(string, byte[], int, HashAlgorithmName, int)"/>
/// and <see cref="CryptographicOperations.FixedTimeEquals"/>.
/// </summary>
public sealed class PasswordHasher : IPasswordHasher
{
    private const string V2Prefix = "v2.";
    private const int SaltSize = 16;
    private const int HashSize = 32;
    private const int Iterations = 100_000;

    // Legacy V1 compatibility constants (16-byte salt + 20-byte hash, 10,000 iterations, SHA-256).
    private const int LegacyHashSize = 20;
    private const int LegacyIterations = 10_000;

    /// <inheritdoc />
    public string HashPassword(string password)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);

        Span<byte> salt = stackalloc byte[SaltSize];
        RandomNumberGenerator.Fill(salt);

        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, HashSize);

        var combined = new byte[SaltSize + HashSize];
        salt.CopyTo(combined);
        Buffer.BlockCopy(hash, 0, combined, SaltSize, HashSize);

        return $"{V2Prefix}{Convert.ToBase64String(combined)}";
    }

    /// <inheritdoc />
    public bool VerifyPassword(string password, string storedHash)
    {
        if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(storedHash))
        {
            return false;
        }

        if (storedHash.StartsWith(V2Prefix, StringComparison.Ordinal))
        {
            return VerifyPayload(
                password,
                storedHash.AsSpan(V2Prefix.Length),
                SaltSize,
                HashSize,
                Iterations);
        }

        // Legacy V1 unprefixed base64 payload (16-byte salt + 20-byte SHA-256 PBKDF2 @ 10,000 iterations)
        return VerifyPayload(
            password,
            storedHash.AsSpan(),
            SaltSize,
            LegacyHashSize,
            LegacyIterations);
    }

    /// <inheritdoc />
    public bool NeedsRehash(string storedHash) =>
        string.IsNullOrEmpty(storedHash) || !storedHash.StartsWith(V2Prefix, StringComparison.Ordinal);

    private static bool VerifyPayload(
        string password,
        ReadOnlySpan<char> base64Payload,
        int saltSize,
        int hashSize,
        int iterations)
    {
        var expectedLength = saltSize + hashSize;
        var decoded = new byte[expectedLength];
        if (!Convert.TryFromBase64Chars(base64Payload, decoded, out var bytesWritten) || bytesWritten != expectedLength)
        {
            return false;
        }

        ReadOnlySpan<byte> salt = decoded.AsSpan(0, saltSize);
        ReadOnlySpan<byte> storedSubkey = decoded.AsSpan(saltSize, hashSize);

        var computedSubkey = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            iterations,
            HashAlgorithmName.SHA256,
            hashSize);

        return CryptographicOperations.FixedTimeEquals(computedSubkey, storedSubkey);
    }
}
