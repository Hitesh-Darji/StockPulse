namespace WarehouseHub.Application.Abstractions;

/// <summary>
/// Password hashing and verification.
/// </summary>
public interface IPasswordHasher
{
    string HashPassword(string password);
    bool VerifyPassword(string password, string passwordHash);
}
