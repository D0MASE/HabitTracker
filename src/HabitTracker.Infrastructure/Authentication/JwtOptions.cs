using System.ComponentModel.DataAnnotations;

namespace HabitTracker.Infrastructure.Authentication;

/// <summary>
/// "Jwt" section of the configuration. The signing key is NOT in appsettings.json (it is committed to git):
/// locally it lives in user-secrets, on the server in the environment variable Jwt__Key.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required]
    public string Issuer { get; init; } = string.Empty;

    [Required]
    public string Audience { get; init; } = string.Empty;

    // HS256 needs a key of at least 256 bits = 32 bytes.
    [Required]
    [MinLength(32)]
    public string Key { get; init; } = string.Empty;

    [Range(1, 60)]
    public int AccessTokenMinutes { get; init; } = 15;

    [Range(1, 90)]
    public int RefreshTokenDays { get; init; } = 7;
}
