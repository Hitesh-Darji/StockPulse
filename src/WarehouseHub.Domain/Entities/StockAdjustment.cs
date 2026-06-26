using WarehouseHub.Domain.Common;
using WarehouseHub.Domain.Enums;

namespace WarehouseHub.Domain.Entities;

/// <summary>
/// Stock adjustment document.
/// </summary>
public sealed class StockAdjustment : BaseEntity
{
    public string AdjustmentNumber { get; set; } = string.Empty;
    public int WarehouseId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DocumentStatus Status { get; set; } = DocumentStatus.Pending;
    public DateTime AdjustmentDate { get; set; } = DateTime.UtcNow;
    public ICollection<StockAdjustmentLine> Lines { get; set; } = new List<StockAdjustmentLine>();
}
