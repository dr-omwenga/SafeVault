using Microsoft.AspNetCore.Cryptography.KeyDerivation;
using System.Security.Cryptography;

namespace SafeVault.Security;

/// <summary>
/// Provides PBKDF2-based password hashing and verification.
/// Each hash embeds a unique random salt so rainbow-table attacks are not viable.
/// Verification uses a constant-time comparison to prevent timing-based attacks.
/// </summary>
public static class PasswordHasher
{
    private const int SaltSize = 16;          // 128-bit salt
    private const int HashSize = 32;          // 256-bit derived key
    private const int Iterations = 100_000;   // OWASP-recommended minimum for PBKDF2-SHA256

    /// <summary>
    /// Hashes a plain-text password. The returned string contains both the salt
    /// and the derived key, separated by a period, so <see cref="VerifyPassword"/>
    /// can reconstruct the hash for comparison without storing the salt separately.
    /// </summary>
    public static string HashPassword(string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);

        byte[] hash = KeyDerivation.Pbkdf2(
            password: password,
            salt: salt,
            prf: KeyDerivationPrf.HMACSHA256,
            iterationCount: Iterations,
            numBytesRequested: HashSize);

        return $"{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }

    /// <summary>
    /// Verifies a plain-text password against a previously stored hash string.
    /// Returns <c>false</c> for any malformed or mismatched input.
    /// </summary>
    public static bool VerifyPassword(string password, string storedHash)
    {
        var parts = storedHash.Split('.');
        if (parts.Length != 2)
            return false;

        byte[] salt;
        byte[] expectedHash;

        try
        {
            salt = Convert.FromBase64String(parts[0]);
            expectedHash = Convert.FromBase64String(parts[1]);
        }
        catch (FormatException)
        {
            return false;
        }

        byte[] actualHash = KeyDerivation.Pbkdf2(
            password: password,
            salt: salt,
            prf: KeyDerivationPrf.HMACSHA256,
            iterationCount: Iterations,
            numBytesRequested: HashSize);

        // Constant-time comparison prevents timing-based credential enumeration.
        return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
    }
}
