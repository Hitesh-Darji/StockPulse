namespace WarehouseHub.Domain.Entities;

/// <summary>
/// Stock adjustment line item.
/// </summary>
public sealed class StockAdjustmentLine
{
    public int Id { get; set; }
    public int StockAdjustmentId { get; set; }
    public int ProductId { get; set; }
    public int QuantityChange { get; set; }
}
