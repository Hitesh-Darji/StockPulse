using WarehouseHub.Domain.Common;
using WarehouseHub.Domain.Enums;

namespace WarehouseHub.Domain.Entities;

/// <summary>
/// Goods receipt header.
/// </summary>
public sealed class GoodsReceipt : BaseEntity
{
    public string ReceiptNumber { get; set; } = string.Empty;
    public int? PurchaseOrderId { get; set; }
    public int WarehouseId { get; set; }
    public DocumentStatus Status { get; set; } = DocumentStatus.Pending;
    public DateTime ReceivedDate { get; set; } = DateTime.UtcNow;
    public ICollection<GoodsReceiptLine> Lines { get; set; } = new List<GoodsReceiptLine>();
}
