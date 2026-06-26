namespace WarehouseHub.Application.Abstractions;

/// <summary>
/// Contract for JWT token generation.
/// </summary>
public interface IJwtTokenService
{
    /// <summary>
    /// Creates an access token for user.
    /// </summary>
    string CreateAccessToken(int userId, string userName, IReadOnlyCollection<string> permissions, bool rememberMe, int tokenVersion);
}
