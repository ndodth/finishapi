namespace PCF.API.Modules.Auth;

/// <summary>
/// Interface สำหรับ Password Hashing Service
/// </summary>
public interface IPasswordHasher
{
    /// <summary>
    /// Hash password ด้วย BCrypt
    /// </summary>
    string HashPassword(string password);

    /// <summary>
    /// ตรวจสอบว่า password ตรงกับ hash หรือไม่
    /// </summary>
    bool VerifyPassword(string password, string hash);
}
