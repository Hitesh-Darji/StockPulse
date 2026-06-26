using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WarehouseHub.API.Extensions;
using WarehouseHub.API.Models.v1;
using WarehouseHub.Domain.Enums;
using WarehouseHub.Infrastructure.Persistence;
using WarehouseHub.Shared.Contracts;

namespace WarehouseHub.API.Controllers.v1;

/// <summary>
/// Dashboard endpoints with live metrics.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/dashboard")]
public sealed class DashboardController : ControllerBase
{
    private readonly WarehouseHubDbContext _dbContext;

    public DashboardController(WarehouseHubDbContext dbContext) => _dbContext = dbContext;

    /// <summary>
    /// Gets dashboard summary cards.
    /// </summary>
    [HttpGet("summary")]
    [HasPermission("Dashboard.View")]
    public async Task<IActionResult> GetSummaryAsync(CancellationToken cancellationToken)
    {
        int productCount = await _dbContext.Products.CountAsync(cancellationToken);
        int warehouseCount = await _dbContext.Warehouses.CountAsync(cancellationToken);
        int supplierCount = await _dbContext.Suppliers.CountAsync(cancellationToken);

        int lowStock = await (from i in _dbContext.InventoryItems
                              join p in _dbContext.Products on i.ProductId equals p.Id
                              where i.QuantityOnHand <= p.ReorderLevel
                              select i).CountAsync(cancellationToken);

        int highStock = await (from i in _dbContext.InventoryItems
                               join p in _dbContext.Products on i.ProductId equals p.Id
                               where i.QuantityOnHand > p.ReorderLevel * 3
                               select i).CountAsync(cancellationToken);

        int normalStock = await (from i in _dbContext.InventoryItems
                                 join p in _dbContext.Products on i.ProductId equals p.Id
                                 where i.QuantityOnHand > p.ReorderLevel && i.QuantityOnHand <= p.ReorderLevel * 3
                                 select i).CountAsync(cancellationToken);

        decimal inventoryValue = await (from i in _dbContext.InventoryItems
                                        join p in _dbContext.Products on i.ProductId equals p.Id
                                        select i.QuantityOnHand * p.UnitPrice).SumAsync(cancellationToken);

        int pendingTransfers = await _dbContext.StockTransfers.CountAsync(x => x.Status == DocumentStatus.Pending, cancellationToken);
        int pendingPurchases = await _dbContext.PurchaseOrders.CountAsync(x => x.Status == DocumentStatus.Pending, cancellationToken);
        int pendingReceipts = await _dbContext.GoodsReceipts.CountAsync(x => x.Status == DocumentStatus.Pending, cancellationToken);
        int pendingAdjustments = await _dbContext.StockAdjustments.CountAsync(x => x.Status == DocumentStatus.Pending, cancellationToken);
        int completedToday = await _dbContext.InventoryTransactions.CountAsync(
            x => x.CreatedDate >= DateTime.UtcNow.Date, cancellationToken);

        var data = new
        {
            Products = productCount,
            Warehouses = warehouseCount,
            Suppliers = supplierCount,
            InventoryValue = inventoryValue,
            LowStock = lowStock,
            HighStock = highStock,
            NormalStock = normalStock,
            PendingTransfers = pendingTransfers,
            PendingPurchases = pendingPurchases,
            PendingReceipts = pendingReceipts,
            PendingAdjustments = pendingAdjustments,
            MovementsToday = completedToday
        };

        return Ok(ApiResponse<object>.Ok(data, "Summary loaded.", HttpContext.TraceIdentifier));
    }

    /// <summary>
    /// Gets inventory grouped by category for charts.
    /// </summary>
    [HttpGet("inventory-by-category")]
    [HasPermission("Dashboard.View")]
    public async Task<IActionResult> GetInventoryByCategoryAsync(CancellationToken cancellationToken)
    {
        var data = await (from i in _dbContext.InventoryItems
                          join p in _dbContext.Products on i.ProductId equals p.Id
                          join c in _dbContext.Categories on p.CategoryId equals c.Id
                          group i by c.Name into g
                          select new { Category = g.Key, Quantity = g.Sum(x => x.QuantityOnHand) })
            .OrderByDescending(x => x.Quantity)
            .ToListAsync(cancellationToken);

        return Ok(ApiResponse<object>.Ok(data, "Inventory by category loaded.", HttpContext.TraceIdentifier));
    }

    /// <summary>
    /// Gets monthly purchase totals.
    /// </summary>
    [HttpGet("monthly-purchases")]
    [HasPermission("Dashboard.View")]
    public async Task<IActionResult> GetMonthlyPurchasesAsync(CancellationToken cancellationToken)
    {
        var data = await _dbContext.PurchaseOrders
            .GroupBy(x => new { x.OrderDate.Year, x.OrderDate.Month })
            .Select(g => new
            {
                Year = g.Key.Year,
                Month = g.Key.Month,
                TotalAmount = g.Sum(x => x.TotalAmount),
                OrderCount = g.Count()
            })
            .OrderBy(x => x.Year).ThenBy(x => x.Month)
            .Take(12)
            .ToListAsync(cancellationToken);

        return Ok(ApiResponse<object>.Ok(data, "Monthly purchases loaded.", HttpContext.TraceIdentifier));
    }

    /// <summary>
    /// Gets monthly stock movement (transfers + adjustments).
    /// </summary>
    [HttpGet("monthly-stock-movement")]
    [HasPermission("Dashboard.View")]
    public async Task<IActionResult> GetMonthlyStockMovementAsync(CancellationToken cancellationToken)
    {
        var transfers = await _dbContext.StockTransfers
            .GroupBy(x => new { x.RequestDate.Year, x.RequestDate.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Count = g.Count() })
            .ToListAsync(cancellationToken);

        var adjustments = await _dbContext.StockAdjustments
            .GroupBy(x => new { x.AdjustmentDate.Year, x.AdjustmentDate.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Count = g.Count() })
            .ToListAsync(cancellationToken);

        var data = transfers.Concat(adjustments)
            .GroupBy(x => new { x.Year, x.Month })
            .Select(g => new
            {
                Year = g.Key.Year,
                Month = g.Key.Month,
                MovementCount = g.Sum(x => x.Count)
            })
            .OrderBy(x => x.Year).ThenBy(x => x.Month)
            .Take(12)
            .ToList();

        return Ok(ApiResponse<object>.Ok(data, "Monthly stock movement loaded.", HttpContext.TraceIdentifier));
    }

    [HttpGet("inventory-by-warehouse")]
    [HasPermission("Dashboard.View")]
    public async Task<IActionResult> GetInventoryByWarehouseAsync(CancellationToken cancellationToken)
    {
        var data = await (from i in _dbContext.InventoryItems
                          join w in _dbContext.Warehouses on i.WarehouseId equals w.Id
                          group i by w.Name into g
                          select new { Warehouse = g.Key, Quantity = g.Sum(x => x.QuantityOnHand) })
            .OrderByDescending(x => x.Quantity)
            .ToListAsync(cancellationToken);

        return Ok(ApiResponse<object>.Ok(data, "Inventory by warehouse loaded.", HttpContext.TraceIdentifier));
    }

    [HttpGet("stock-health")]
    [HasPermission("Dashboard.View")]
    public async Task<IActionResult> GetStockHealthAsync(CancellationToken cancellationToken)
    {
        var rows = await (from i in _dbContext.InventoryItems
                          join p in _dbContext.Products on i.ProductId equals p.Id
                          select new { i.QuantityOnHand, p.ReorderLevel }).ToListAsync(cancellationToken);

        int low = rows.Count(x => x.QuantityOnHand <= x.ReorderLevel);
        int high = rows.Count(x => x.QuantityOnHand > x.ReorderLevel * 3);
        int normal = rows.Count - low - high;

        var data = new[]
        {
            new { Label = "Low Stock", Count = low },
            new { Label = "Normal", Count = normal },
            new { Label = "High Stock", Count = high }
        };

        return Ok(ApiResponse<object>.Ok(data, "Stock health loaded.", HttpContext.TraceIdentifier));
    }

    [HttpGet("document-pipeline")]
    [HasPermission("Dashboard.View")]
    public async Task<IActionResult> GetDocumentPipelineAsync(CancellationToken cancellationToken)
    {
        var data = new[]
        {
            new { Document = "Purchase Orders", Pending = await _dbContext.PurchaseOrders.CountAsync(x => x.Status == DocumentStatus.Pending, cancellationToken), Approved = await _dbContext.PurchaseOrders.CountAsync(x => x.Status == DocumentStatus.Approved, cancellationToken), Completed = await _dbContext.PurchaseOrders.CountAsync(x => x.Status == DocumentStatus.Completed, cancellationToken) },
            new { Document = "Goods Receipts", Pending = await _dbContext.GoodsReceipts.CountAsync(x => x.Status == DocumentStatus.Pending, cancellationToken), Approved = await _dbContext.GoodsReceipts.CountAsync(x => x.Status == DocumentStatus.Approved, cancellationToken), Completed = await _dbContext.GoodsReceipts.CountAsync(x => x.Status == DocumentStatus.Completed, cancellationToken) },
            new { Document = "Stock Transfers", Pending = await _dbContext.StockTransfers.CountAsync(x => x.Status == DocumentStatus.Pending, cancellationToken), Approved = await _dbContext.StockTransfers.CountAsync(x => x.Status == DocumentStatus.Approved, cancellationToken), Completed = await _dbContext.StockTransfers.CountAsync(x => x.Status == DocumentStatus.Completed, cancellationToken) },
            new { Document = "Adjustments", Pending = await _dbContext.StockAdjustments.CountAsync(x => x.Status == DocumentStatus.Pending, cancellationToken), Approved = await _dbContext.StockAdjustments.CountAsync(x => x.Status == DocumentStatus.Approved, cancellationToken), Completed = await _dbContext.StockAdjustments.CountAsync(x => x.Status == DocumentStatus.Completed, cancellationToken) }
        };

        return Ok(ApiResponse<object>.Ok(data, "Document pipeline loaded.", HttpContext.TraceIdentifier));
    }

    [HttpGet("recent-movements")]
    [HasPermission("Dashboard.View")]
    public async Task<IActionResult> GetRecentMovementsAsync(CancellationToken cancellationToken)
    {
        var data = await (from t in _dbContext.InventoryTransactions.AsNoTracking()
                          join w in _dbContext.Warehouses on t.WarehouseId equals w.Id
                          join p in _dbContext.Products on t.ProductId equals p.Id
                          orderby t.CreatedDate descending
                          select new
                          {
                              t.ReferenceNumber,
                              TransactionType = t.TransactionType.ToString(),
                              WarehouseName = w.Name,
                              ProductSku = p.Sku,
                              t.QuantityChange,
                              t.QuantityAfter,
                              t.CreatedDate
                          })
            .Take(10)
            .ToListAsync(cancellationToken);

        return Ok(ApiResponse<object>.Ok(data, "Recent movements loaded.", HttpContext.TraceIdentifier));
    }
}
