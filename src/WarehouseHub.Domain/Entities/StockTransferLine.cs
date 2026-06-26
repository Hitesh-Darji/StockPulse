namespace WarehouseHub.Domain.Entities;

/// <summary>
/// Stock transfer line item.
/// </summary>
public sealed class StockTransferLine
{
    public int Id { get; set; }
    public int StockTransferId { get; set; }
    public int ProductId { get; set; }
    public int Quantity { get; set; }
}
