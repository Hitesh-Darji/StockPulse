using WarehouseHub.Domain.Common;
using WarehouseHub.Domain.Enums;

namespace WarehouseHub.Domain.Entities;

/// <summary>
/// Audit trail for every inventory quantity change.
/// </summary>
public sealed class InventoryTransaction : BaseEntity
{
    public int WarehouseId { get; set; }
    public int ProductId { get; set; }
    public int QuantityChange { get; set; }
    public int QuantityAfter { get; set; }
    public InventoryTransactionType TransactionType { get; set; }
    public string ReferenceType { get; set; } = string.Empty;
    public string ReferenceNumber { get; set; } = string.Empty;
    public string? Notes { get; set; }
}
