using Microsoft.EntityFrameworkCore;
using WarehouseHub.Infrastructure.Persistence;

namespace WarehouseHub.Infrastructure.Services;

/// <summary>
/// Stock availability checks for operational documents.
/// </summary>
public sealed class StockValidationService
{
    private readonly WarehouseHubDbContext _dbContext;

    public StockValidationService(WarehouseHubDbContext dbContext) => _dbContext = dbContext;

    public async Task<(bool Ok, string Message)> ValidateSufficientStockAsync(
        int warehouseId,
        IReadOnlyList<(int ProductId, int Quantity)> lines,
        CancellationToken cancellationToken)
    {
        foreach ((int productId, int quantity) in lines)
        {
            if (quantity <= 0)
            {
                return (false, "Line quantity must be greater than zero.");
            }

            int onHand = await _dbContext.InventoryItems.AsNoTracking()
                .Where(x => x.WarehouseId == warehouseId && x.ProductId == productId)
                .Select(x => x.QuantityOnHand)
                .FirstOrDefaultAsync(cancellationToken);

            if (onHand < quantity)
            {
                string? sku = await _dbContext.Products.AsNoTracking()
                    .Where(x => x.Id == productId)
                    .Select(x => x.Sku)
                    .FirstOrDefaultAsync(cancellationToken);
                return (false, $"Insufficient stock for {sku ?? "product"} at source location. On hand: {onHand}, required: {quantity}.");
            }
        }

        return (true, string.Empty);
    }
}
