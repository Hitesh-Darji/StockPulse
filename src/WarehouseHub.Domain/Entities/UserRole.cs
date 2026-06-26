namespace WarehouseHub.Domain.Entities;

/// <summary>
/// Join table between user and role.
/// </summary>
public sealed class UserRole
{
    public int UserId { get; set; }
    public int RoleId { get; set; }
}
