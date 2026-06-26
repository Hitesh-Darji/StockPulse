using WarehouseHub.Domain.Common;

namespace WarehouseHub.Domain.Entities;

/// <summary>
/// Previous password hashes for reuse prevention.
/// </summary>
public sealed class PasswordHistory : BaseEntity
{
    public int UserId { get; set; }
    public string PasswordHash { get; set; } = string.Empty;
}
