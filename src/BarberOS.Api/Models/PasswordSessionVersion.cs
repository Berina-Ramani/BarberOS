using System.Security.Cryptography;
using System.Text;

namespace BarberOS.Api.Models;

public static class PasswordSessionVersion
{
    public static string For(string passwordHash) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(passwordHash)));
}
