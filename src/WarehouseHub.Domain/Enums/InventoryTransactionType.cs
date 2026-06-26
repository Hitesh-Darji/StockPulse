namespace WarehouseHub.Domain.Enums;

/// <summary>
/// Types of inventory quantity movements.
/// </summary>
public enum InventoryTransactionType
{
    OpeningStock = 1,
    GoodsReceipt = 2,
    TransferIn = 3,
    TransferOut = 4,
    Adjustment = 5,
    ManualUpdate = 6
}
