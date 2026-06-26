using WarehouseHub.Domain.Common;

namespace WarehouseHub.Domain.Entities;

/// <summary>
/// Application setting key-value pair.
/// </summary>
public sealed class AppSetting : BaseEntity
{
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string Category { get; set; } = "General";
    public string Description { get; set; } = string.Empty;
}
