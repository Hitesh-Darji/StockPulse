using WarehouseHub.Domain.Common;

namespace WarehouseHub.Domain.Entities;

/// <summary>
/// Supplier master entity.
/// </summary>
public sealed class Supplier : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string ContactPerson { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}
