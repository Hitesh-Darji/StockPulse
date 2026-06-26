namespace WarehouseHub.Infrastructure.Security;

/// <summary>
/// JWT options.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";
    public string Issuer { get; init; } = string.Empty;
    public string Audience { get; init; } = string.Empty;
    public string SecretKey { get; init; } = string.Empty;
    public int AccessTokenMinutes { get; init; } = 30;
    public int AccessTokenRememberMeDays { get; init; } = 7;
    public int RefreshTokenDays { get; init; } = 1;
    public int RefreshTokenRememberMeDays { get; init; } = 30;
}
