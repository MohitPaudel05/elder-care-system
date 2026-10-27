using Microsoft.Extensions.Configuration;

namespace ElderCare.Infrastructure.Identity;

public class JwtSettings
{
    public string Key { get; init; } = string.Empty;
    public string Issuer { get; init; } = "ElderCare.Api";
    public string Audience { get; init; } = "ElderCare.Client";
    public int ExpiryMinutes { get; init; } = 60;

    public static JwtSettings FromConfiguration(IConfiguration configuration)
    {
        var key = configuration["Jwt:Key"];
        if (string.IsNullOrWhiteSpace(key) || key.Length < 32)
            throw new InvalidOperationException("Jwt:Key must be set and at least 32 characters long.");

        return new JwtSettings
        {
            Key = key,
            Issuer = configuration["Jwt:Issuer"] ?? "ElderCare.Api",
            Audience = configuration["Jwt:Audience"] ?? "ElderCare.Client",
            ExpiryMinutes = int.TryParse(configuration["Jwt:ExpiryMinutes"], out var minutes) ? minutes : 60
        };
    }
}