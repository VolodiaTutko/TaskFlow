using System.Text;
using Microsoft.Extensions.Configuration;

namespace TaskFlow.Infrastructure.Authentication;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";
    private const int MinSigningKeyBytes = 32;

    public required string Issuer { get; init; }
    public required string Audience { get; init; }
    public required string SigningKey { get; init; }
    public required int AccessTokenMinutes { get; init; }
    public required int RefreshTokenDays { get; init; }

    public static JwtOptions FromConfiguration(IConfiguration configuration)
    {
        var section = configuration.GetSection(SectionName);

        var signingKey = Require(section, "SigningKey");
        if (Encoding.UTF8.GetByteCount(signingKey) < MinSigningKeyBytes)
        {
            throw new InvalidOperationException(
                $"Configuration value 'Jwt:SigningKey' must be at least {MinSigningKeyBytes} bytes long.");
        }

        if (!int.TryParse(section["AccessTokenMinutes"], out var minutes) || minutes <= 0)
        {
            throw new InvalidOperationException(
                "Configuration value 'Jwt:AccessTokenMinutes' must be a positive integer.");
        }

        if (!int.TryParse(section["RefreshTokenDays"], out var refreshDays) || refreshDays <= 0)
        {
            throw new InvalidOperationException(
                "Configuration value 'Jwt:RefreshTokenDays' must be a positive integer.");
        }

        return new JwtOptions
        {
            Issuer = Require(section, "Issuer"),
            Audience = Require(section, "Audience"),
            SigningKey = signingKey,
            AccessTokenMinutes = minutes,
            RefreshTokenDays = refreshDays
        };
    }

    private static string Require(IConfigurationSection section, string key) =>
        section[key] is { Length: > 0 } value
            ? value
            : throw new InvalidOperationException(
                $"Configuration value 'Jwt:{key}' is missing.");
}