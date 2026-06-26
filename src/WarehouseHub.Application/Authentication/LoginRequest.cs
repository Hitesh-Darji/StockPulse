namespace WarehouseHub.Application.Authentication;

/// <summary>
/// Login command model.
/// </summary>
public sealed class LoginRequest
{
    public required string UserName { get; init; }
    public required string Password { get; init; }
    public bool RememberMe { get; init; }
}
