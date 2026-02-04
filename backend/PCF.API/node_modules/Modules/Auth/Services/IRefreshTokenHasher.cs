namespace PCF.API.Modules.Auth;

/// <summary>
/// Interface สำหรับการ hash และ verify refresh tokens
/// </summary>
public interface IRefreshTokenHasher
{
    /// <summary>
    /// Hash refresh token สำหรับเก็บใน database
    /// </summary>
    /// <param name="token">Refresh token (plain text)</param>
    /// <returns>Hashed token (SHA256)</returns>
    string HashToken(string token);

    /// <summary>
    /// Verify refresh token กับ hash ที่เก็บไว้
    /// </summary>
    /// <param name="token">Refresh token ที่ส่งมาจาก client (plain text)</param>
    /// <param name="hashedToken">Hashed token ที่เก็บใน database</param>
    /// <returns>True ถ้า token ตรงกัน</returns>
    bool VerifyToken(string token, string hashedToken);
}
