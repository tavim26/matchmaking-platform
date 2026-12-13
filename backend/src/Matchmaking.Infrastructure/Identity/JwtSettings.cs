using System.Text;
using Microsoft.Extensions.Configuration;

namespace Matchmaking.Infrastructure.Identity;

public class JwtSettings
{
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public string Key { get; set; } = string.Empty;
    public int ExpiresMinutes { get; set; } = 60;

    // Fails fast when the signing key is missing or too short
    public static JwtSettings Load(IConfiguration configuration)
    {
        var settings = configuration.GetSection("Jwt").Get<JwtSettings>();

        if (settings is null || Encoding.UTF8.GetByteCount(settings.Key) < 32)
        {
            throw new InvalidOperationException(
                "Jwt:Key is missing from the configuration or is shorter than 32 bytes.");
        }

        return settings;
    }
}