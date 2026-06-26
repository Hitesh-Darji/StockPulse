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
/// Inventory movement audit log endpoints.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/inventory-transactions")]
public sealed class InventoryTransactionsController : ControllerBase
{
    private readonly WarehouseHubDbContext _dbContext;

    public InventoryTransactionsController(WarehouseHubDbContext dbContext) => _dbContext = dbContext;

    [HttpGet]
    [HasPermission("Inventory.View")]
    public async Task<IActionResult> GetAsync(
        [FromQuery] PaginationRequest request,
        [FromQuery] InventoryTransactionType? transactionType,
        CancellationToken cancellationToken)
    {
        var query = from t in _dbContext.InventoryTransactions.AsNoTracking()
                    join w in _dbContext.Warehouses on t.WarehouseId equals w.Id
                    join p in _dbContext.Products on t.ProductId equals p.Id
                    select new { t, w, p };

        if (transactionType.HasValue)
        {
            query = query.Where(x => x.t.TransactionType == transactionType.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            query = query.Where(x =>
                x.w.Name.Contains(request.Search) ||
                x.p.Name.Contains(request.Search) ||
                x.p.Sku.Contains(request.Search) ||
                x.t.ReferenceNumber.Contains(request.Search) ||
                x.t.ReferenceType.Contains(request.Search));
        }

        int total = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderByDescending(x => x.t.CreatedDate)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(x => new
            {
                x.t.PublicId,
                WarehouseName = x.w.Name,
                ProductName = x.p.Name,
                ProductSku = x.p.Sku,
                x.t.QuantityChange,
                x.t.QuantityAfter,
                TransactionType = x.t.TransactionType.ToString(),
                x.t.ReferenceType,
                x.t.ReferenceNumber,
                x.t.Notes,
                x.t.CreatedByUserId,
                x.t.CreatedDate
            })
            .ToListAsync(cancellationToken);

        var names = await _dbContext.ResolveNamesAsync(
            rows.Select(x => x.CreatedByUserId),
            cancellationToken);

        var items = rows.Select(x => new
        {
            x.PublicId,
            x.WarehouseName,
            x.ProductName,
            x.ProductSku,
            x.QuantityChange,
            x.QuantityAfter,
            x.TransactionType,
            x.ReferenceType,
            x.ReferenceNumber,
            x.Notes,
            CreatedBy = AuditUserResolver.ResolveName(names, x.CreatedByUserId),
            x.CreatedDate,
        }).ToList();

        return Ok(ApiResponse<PagedResult<object>>.Ok(
            new PagedResult<object> { Items = items, PageNumber = request.PageNumber, PageSize = request.PageSize, TotalCount = total },
            "Inventory transactions loaded.",
            HttpContext.TraceIdentifier));
    }
}
