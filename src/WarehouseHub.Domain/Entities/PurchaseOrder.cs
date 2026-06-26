using WarehouseHub.Domain.Common;
using WarehouseHub.Domain.Enums;

namespace WarehouseHub.Domain.Entities;

/// <summary>
/// Purchase order header.
/// </summary>
public sealed class PurchaseOrder : BaseEntity
{
    public string OrderNumber { get; set; } = string.Empty;
    public int SupplierId { get; set; }
    public int WarehouseId { get; set; }
    public DocumentStatus Status { get; set; } = DocumentStatus.Pending;
    public DateTime OrderDate { get; set; } = DateTime.UtcNow;
    public decimal TotalAmount { get; set; }
    public ICollection<PurchaseOrderLine> Lines { get; set; } = new List<PurchaseOrderLine>();
}
