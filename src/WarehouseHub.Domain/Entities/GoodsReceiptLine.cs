namespace WarehouseHub.Domain.Entities;

/// <summary>
/// Goods receipt line item.
/// </summary>
public sealed class GoodsReceiptLine
{
    public int Id { get; set; }
    public int GoodsReceiptId { get; set; }
    public int ProductId { get; set; }
    public int Quantity { get; set; }
}
