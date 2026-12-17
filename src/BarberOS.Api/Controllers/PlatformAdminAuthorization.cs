using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace BarberOS.Api.Controllers;

internal static class PlatformAdminAuthorization
{
    public static bool IsAuthorized(ClaimsPrincipal user, string? providedKey, IConfiguration configuration)
    {
        var configuredEmail = configuration["PlatformAdmin:Email"];
        var configuredKey = configuration["PlatformAdmin:Key"];
        var signedInEmail = user.FindFirstValue(ClaimTypes.Email);
        if (string.IsNullOrWhiteSpace(configuredEmail) || string.IsNullOrWhiteSpace(configuredKey) ||
            configuredKey.Length < 32 ||
            string.IsNullOrWhiteSpace(providedKey) ||
            !string.Equals(signedInEmail, configuredEmail, StringComparison.OrdinalIgnoreCase))
            return false;
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(providedKey),
            Encoding.UTF8.GetBytes(configuredKey));
    }
}
