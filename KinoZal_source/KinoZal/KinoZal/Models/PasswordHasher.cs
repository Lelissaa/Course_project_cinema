using System.Security.Cryptography;
using System.Text;

namespace KinoZal.Models;

/// <summary>
/// Хеширование паролей: в хранилище пароли не записываются в открытом виде.
/// </summary>
public static class PasswordHasher
{
    private const string Salt = "KinoZal::";

    public static string Hash(string password)
    {
        byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(Salt + password));
        return Convert.ToHexString(bytes);
    }
}
