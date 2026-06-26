using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WarehouseHub.API.Extensions;
using WarehouseHub.Domain.Enums;
using WarehouseHub.Infrastructure.Persistence;
using WarehouseHub.Shared.Contracts;

namespace WarehouseHub.API.Controllers.v1;

/// <summary>
/// Reporting endpoints.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/reports")]
public sealed class ReportsController : ControllerBase
{
    private readonly WarehouseHubDbContext _dbContext;

    public ReportsController(WarehouseHubDbContext dbContext) => _dbContext = dbContext;

    [HttpGet("inventory-valuation")]
    [HasPermission("Reports.View")]
    public async Task<IActionResult> InventoryValuationAsync(CancellationToken cancellationToken)
    {
        var data = await (from i in _dbContext.InventoryItems
                          join p in _dbContext.Products on i.ProductId equals p.Id
                          join w in _dbContext.Warehouses on i.WarehouseId equals w.Id
                          select new
                          {
                              Warehouse = w.Name,
                              Product = p.Name,
                              p.Sku,
                              i.QuantityOnHand,
                              p.UnitPrice,
                              Value = i.QuantityOnHand * p.UnitPrice
                          })
            .OrderByDescending(x => x.Value)
            .ToListAsync(cancellationToken);

        decimal total = data.Sum(x => x.Value);
        return Ok(ApiResponse<object>.Ok(new { Items = data, TotalValue = total }, "Inventory valuation loaded.", HttpContext.TraceIdentifier));
    }

    [HttpGet("low-stock")]
    [HasPermission("Reports.View")]
    public async Task<IActionResult> LowStockAsync(CancellationToken cancellationToken)
    {
        var data = await (from i in _dbContext.InventoryItems
                          join p in _dbContext.Products on i.ProductId equals p.Id
                          join w in _dbContext.Warehouses on i.WarehouseId equals w.Id
                          where i.QuantityOnHand <= p.ReorderLevel
                          select new
                          {
                              Warehouse = w.Name,
                              Product = p.Name,
                              p.Sku,
                              i.QuantityOnHand,
                              p.ReorderLevel,
                              Shortage = p.ReorderLevel - i.QuantityOnHand
                          })
            .ToListAsync(cancellationToken);

        return Ok(ApiResponse<object>.Ok(data, "Low stock report loaded.", HttpContext.TraceIdentifier));
    }

    [HttpGet("pending-documents")]
    [HasPermission("Reports.View")]
    public async Task<IActionResult> PendingDocumentsAsync(CancellationToken cancellationToken)
    {
        var purchases = await _dbContext.PurchaseOrders
            .Where(x => x.Status == DocumentStatus.Pending)
            .Select(x => new { Type = "Purchase Order", x.OrderNumber, x.OrderDate, x.TotalAmount })
            .ToListAsync(cancellationToken);

        var transfers = await _dbContext.StockTransfers
            .Where(x => x.Status == DocumentStatus.Pending)
            .Select(x => new { Type = "Stock Transfer", Number = x.TransferNumber, Date = x.RequestDate, Amount = 0m })
            .ToListAsync(cancellationToken);

        var receipts = await _dbContext.GoodsReceipts
            .Where(x => x.Status == DocumentStatus.Pending)
            .Select(x => new { Type = "Goods Receipt", Number = x.ReceiptNumber, Date = x.ReceivedDate, Amount = 0m })
            .ToListAsync(cancellationToken);

        return Ok(ApiResponse<object>.Ok(new { Purchases = purchases, Transfers = transfers, Receipts = receipts }, "Pending documents loaded.", HttpContext.TraceIdentifier));
    }

    [HttpGet("monthly-stock-movement")]
    [HasPermission("Reports.View")]
    public async Task<IActionResult> MonthlyStockMovementAsync(CancellationToken cancellationToken)
    {
        var receipts = await _dbContext.GoodsReceipts
            .Where(x => x.Status == DocumentStatus.Completed)
            .GroupBy(x => new { x.ReceivedDate.Year, x.ReceivedDate.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Inbound = g.Count(), Outbound = 0 })
            .ToListAsync(cancellationToken);

        var transfers = await _dbContext.StockTransfers
            .Where(x => x.Status == DocumentStatus.Completed)
            .GroupBy(x => new { x.RequestDate.Year, x.RequestDate.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Inbound = 0, Outbound = g.Count() })
            .ToListAsync(cancellationToken);

        var merged = receipts.Concat(transfers)
            .GroupBy(x => new { x.Year, x.Month })
            .Select(g => new
            {
                g.Key.Year,
                g.Key.Month,
                Inbound = g.Sum(x => x.Inbound),
                Outbound = g.Sum(x => x.Outbound)
            })
            .OrderBy(x => x.Year).ThenBy(x => x.Month)
            .ToList();

        return Ok(ApiResponse<object>.Ok(merged, "Monthly stock movement loaded.", HttpContext.TraceIdentifier));
    }
}
