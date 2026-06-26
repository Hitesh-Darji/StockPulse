using WarehouseHub.Domain.Common;

namespace WarehouseHub.Domain.Entities;

/// <summary>
/// Audit log record.
/// </summary>
public sealed class AuditLog : BaseEntity
{
    public string UserName { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string Module { get; set; } = string.Empty;
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public string? IpAddress { get; set; }
    public string? Browser { get; set; }
    public string CorrelationId { get; set; } = string.Empty;
}
