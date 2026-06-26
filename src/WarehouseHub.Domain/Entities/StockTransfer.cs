using WarehouseHub.Domain.Common;
using WarehouseHub.Domain.Enums;

namespace WarehouseHub.Domain.Entities;

/// <summary>
/// Stock transfer between warehouses.
/// </summary>
public sealed class StockTransfer : BaseEntity
{
    public string TransferNumber { get; set; } = string.Empty;
    public int FromWarehouseId { get; set; }
    public int ToWarehouseId { get; set; }
    public DocumentStatus Status { get; set; } = DocumentStatus.Pending;
    public DateTime RequestDate { get; set; } = DateTime.UtcNow;
    public ICollection<StockTransferLine> Lines { get; set; } = new List<StockTransferLine>();
}
