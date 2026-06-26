using Microsoft.AspNetCore.Identity;
using WarehouseHub.Application.Abstractions;
using WarehouseHub.Domain.Entities;

namespace WarehouseHub.Infrastructure.Security;

/// <summary>
/// ASP.NET Identity PBKDF2 password hasher.
/// </summary>
public sealed class PasswordHasherService : IPasswordHasher
{
    private readonly PasswordHasher<User> _hasher = new();

    public string HashPassword(string password) => _hasher.HashPassword(null!, password);

    public bool VerifyPassword(string password, string passwordHash)
    {
        if (string.IsNullOrEmpty(passwordHash))
        {
            return false;
        }

        // Legacy plaintext passwords (pre-hashing migration) are not valid Identity hashes.
        if (!LooksLikeIdentityHash(passwordHash))
        {
            return false;
        }

        try
        {
            return _hasher.VerifyHashedPassword(null!, passwordHash, password) != PasswordVerificationResult.Failed;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static bool LooksLikeIdentityHash(string value) =>
        value.Length > 20 && value.StartsWith("AQAAAA", StringComparison.Ordinal);
}
