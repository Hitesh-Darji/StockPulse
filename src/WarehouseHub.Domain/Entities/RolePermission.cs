namespace WarehouseHub.Domain.Entities;

/// <summary>
/// Join table between role and permission.
/// </summary>
public sealed class RolePermission
{
    public int RoleId { get; set; }
    public int PermissionId { get; set; }
}
