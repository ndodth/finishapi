using System.Security.Cryptography;
using System.Text;

namespace PCF.API.Modules.Auth.Services;

/// <summary>
/// Refresh Token Hasher - ใช้ SHA256 สำหรับ hash refresh tokens
/// เพื่อความปลอดภัยในการเก็บ token ใน database
/// </summary>
public class RefreshTokenHasher : IRefreshTokenHasher
{
    /// <summary>
    /// Hash refresh token ด้วย SHA256
    /// </summary>
    /// <param name="token">Refresh token (plain text)</param>
    /// <returns>Hashed token (Base64 encoded SHA256)</returns>
    public string HashToken(string token)
    {
        if (string.IsNullOrEmpty(token))
        {
            throw new ArgumentException("Token cannot be null or empty", nameof(token));
        }

        using var sha256 = SHA256.Create();
        var tokenBytes = Encoding.UTF8.GetBytes(token);
        var hashBytes = sha256.ComputeHash(tokenBytes);

        // Convert to Base64 for storage (44 characters)
        return Convert.ToBase64String(hashBytes);
    }

    /// <summary>
    /// Verify refresh token กับ hash ที่เก็บไว้
    /// </summary>
    /// <param name="token">Refresh token ที่ส่งมาจาก client (plain text)</param>
    /// <param name="hashedToken">Hashed token ที่เก็บใน database</param>
    /// <returns>True ถ้า token ตรงกัน</returns>
    public bool VerifyToken(string token, string hashedToken)
    {
        if (string.IsNullOrEmpty(token) || string.IsNullOrEmpty(hashedToken))
        {
            return false;
        }

        try
        {
            var computedHash = HashToken(token);

            // Use constant-time comparison to prevent timing attacks
            return CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(computedHash),
                Encoding.UTF8.GetBytes(hashedToken)
            );
        }
        catch
        {
            return false;
        }
    }
}
