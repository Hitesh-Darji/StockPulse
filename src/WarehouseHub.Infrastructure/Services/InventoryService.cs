using Microsoft.EntityFrameworkCore;
using WarehouseHub.Domain.Entities;
using WarehouseHub.Domain.Enums;
using WarehouseHub.Infrastructure.Persistence;

namespace WarehouseHub.Infrastructure.Services;

/// <summary>
/// Stock movement context for inventory transaction logging.
/// </summary>
public sealed record StockMovementContext(
    InventoryTransactionType TransactionType,
    string ReferenceType,
    string ReferenceNumber,
    string? Notes = null,
    int? CreatedByUserId = null);

/// <summary>
/// Handles inventory stock movements and audit logging.
/// </summary>
public sealed class InventoryService
{
    private readonly WarehouseHubDbContext _dbContext;

    public InventoryService(WarehouseHubDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <summary>
    /// Adjusts stock quantity and writes an inventory transaction log entry.
    /// </summary>
    public async Task AdjustStockAsync(
        int warehouseId,
        int productId,
        int quantityChange,
        StockMovementContext context,
        CancellationToken cancellationToken)
    {
        InventoryItem? item = await _dbContext.InventoryItems
            .FirstOrDefaultAsync(x => x.WarehouseId == warehouseId && x.ProductId == productId, cancellationToken);

        int quantityAfter;

        if (item is null)
        {
            if (quantityChange < 0)
            {
                throw new InvalidOperationException("Insufficient stock.");
            }

            item = new InventoryItem
            {
                WarehouseId = warehouseId,
                ProductId = productId,
                QuantityOnHand = quantityChange,
                CreatedByUserId = context.CreatedByUserId,
            };
            _dbContext.InventoryItems.Add(item);
            quantityAfter = quantityChange;
        }
        else
        {
            quantityAfter = item.QuantityOnHand + quantityChange;
            if (quantityAfter < 0)
            {
                throw new InvalidOperationException("Insufficient stock.");
            }

            item.QuantityOnHand = quantityAfter;
            item.UpdatedDate = DateTime.UtcNow;
            item.UpdatedByUserId = context.CreatedByUserId;
        }

        _dbContext.InventoryTransactions.Add(new InventoryTransaction
        {
            WarehouseId = warehouseId,
            ProductId = productId,
            QuantityChange = quantityChange,
            QuantityAfter = quantityAfter,
            TransactionType = context.TransactionType,
            ReferenceType = context.ReferenceType,
            ReferenceNumber = context.ReferenceNumber,
            Notes = context.Notes,
            CreatedByUserId = context.CreatedByUserId,
        });
    }
}
