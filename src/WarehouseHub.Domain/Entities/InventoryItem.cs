using WarehouseHub.Domain.Common;

namespace WarehouseHub.Domain.Entities;

/// <summary>
/// Stock on hand for a product in a warehouse.
/// </summary>
public sealed class InventoryItem : BaseEntity
{
    public int WarehouseId { get; set; }
    public int ProductId { get; set; }
    public int QuantityOnHand { get; set; }
}
