using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WarehouseHub.API.Extensions;
using WarehouseHub.API.Models.v1;
using WarehouseHub.Domain.Enums;
using WarehouseHub.Infrastructure.Persistence;
using WarehouseHub.Infrastructure.Services;
using WarehouseHub.Shared.Contracts;

namespace WarehouseHub.API.Controllers.v1;

/// <summary>
/// Inventory endpoints.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/inventory")]
public sealed class InventoryController : ControllerBase
{
    private readonly WarehouseHubDbContext _dbContext;
    private readonly InventoryService _inventoryService;

    public InventoryController(WarehouseHubDbContext dbContext, InventoryService inventoryService)
    {
        _dbContext = dbContext;
        _inventoryService = inventoryService;
    }

    /// <summary>
    /// Gets paginated inventory stock levels.
    /// </summary>
    [HttpGet]
    [HasPermission("Inventory.View")]
    public async Task<IActionResult> GetAsync([FromQuery] PaginationRequest request, CancellationToken cancellationToken)
    {
        var query = from i in _dbContext.InventoryItems.AsNoTracking()
                    join w in _dbContext.Warehouses on i.WarehouseId equals w.Id
                    join p in _dbContext.Products on i.ProductId equals p.Id
                    select new { i, w, p };

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            query = query.Where(x =>
                x.w.Name.Contains(request.Search) ||
                x.p.Name.Contains(request.Search) ||
                x.p.Sku.Contains(request.Search));
        }

        int total = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderBy(x => x.w.Name)
            .ThenBy(x => x.p.Name)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(x => new
            {
                x.i.PublicId,
                WarehouseName = x.w.Name,
                ProductName = x.p.Name,
                ProductSku = x.p.Sku,
                x.i.QuantityOnHand,
                x.p.ReorderLevel,
                IsLowStock = x.i.QuantityOnHand <= x.p.ReorderLevel,
                x.i.CreatedDate,
                x.i.CreatedByUserId,
                x.i.UpdatedDate,
                x.i.UpdatedByUserId,
            })
            .ToListAsync(cancellationToken);

        var names = await _dbContext.ResolveNamesAsync(
            rows.SelectMany(x => new int?[] { x.CreatedByUserId, x.UpdatedByUserId }),
            cancellationToken);

        var items = rows.Select(x => new
        {
            x.PublicId,
            x.WarehouseName,
            x.ProductName,
            x.ProductSku,
            x.QuantityOnHand,
            x.ReorderLevel,
            x.IsLowStock,
            x.CreatedDate,
            CreatedBy = AuditUserResolver.ResolveName(names, x.CreatedByUserId),
            x.UpdatedDate,
            UpdatedBy = AuditUserResolver.ResolveName(names, x.UpdatedByUserId),
        }).ToList();

        return Ok(ApiResponse<PagedResult<object>>.Ok(
            new PagedResult<object> { Items = items, PageNumber = request.PageNumber, PageSize = request.PageSize, TotalCount = total },
            "Inventory loaded.",
            HttpContext.TraceIdentifier));
    }

    /// <summary>
    /// Opens stock for a product at a warehouse (initial stocking / new SKU at location).
    /// </summary>
    [HttpPost]
    [HasPermission("Inventory.Create")]
    public async Task<IActionResult> CreateAsync([FromBody] InventoryCreateRequest request, CancellationToken cancellationToken)
    {
        int? warehouseId = await _dbContext.Warehouses.Where(x => x.PublicId == request.WarehousePublicId).Select(x => (int?)x.Id).FirstOrDefaultAsync(cancellationToken);
        int? productId = await _dbContext.Products.Where(x => x.PublicId == request.ProductPublicId).Select(x => (int?)x.Id).FirstOrDefaultAsync(cancellationToken);
        if (warehouseId is null || productId is null)
        {
            return NotFound(ApiResponse<object>.Fail("Warehouse or product not found.", HttpContext.TraceIdentifier));
        }

        bool exists = await _dbContext.InventoryItems.AnyAsync(x => x.WarehouseId == warehouseId && x.ProductId == productId, cancellationToken);
        if (exists)
        {
            return BadRequest(ApiResponse<object>.Fail("Stock record already exists for this warehouse and product. Use Edit to adjust quantity.", HttpContext.TraceIdentifier));
        }

        if (request.QuantityOnHand < 0)
        {
            return BadRequest(ApiResponse<object>.Fail("Quantity cannot be negative.", HttpContext.TraceIdentifier));
        }

        await _inventoryService.AdjustStockAsync(
            warehouseId.Value,
            productId.Value,
            request.QuantityOnHand,
            new StockMovementContext(
                InventoryTransactionType.OpeningStock,
                "Inventory",
                "OPENING",
                "Opening stock record created",
                CreatedByUserId: User.GetUserId()),
            cancellationToken);

        Guid publicId = await _dbContext.InventoryItems
            .Where(x => x.WarehouseId == warehouseId && x.ProductId == productId)
            .Select(x => x.PublicId)
            .FirstAsync(cancellationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(new { publicId }, "Inventory record created.", HttpContext.TraceIdentifier));
    }

    [HttpGet("{publicId:guid}")]
    [HasPermission("Inventory.View")]
    public async Task<IActionResult> GetByIdAsync(Guid publicId, CancellationToken cancellationToken)
    {
        var item = await (from i in _dbContext.InventoryItems.AsNoTracking()
                          join w in _dbContext.Warehouses on i.WarehouseId equals w.Id
                          join p in _dbContext.Products on i.ProductId equals p.Id
                          where i.PublicId == publicId
                          select new
                          {
                              i.PublicId,
                              WarehousePublicId = w.PublicId,
                              ProductPublicId = p.PublicId,
                              WarehouseName = w.Name,
                              ProductName = p.Name,
                              ProductSku = p.Sku,
                              i.QuantityOnHand,
                              p.ReorderLevel
                          }).FirstOrDefaultAsync(cancellationToken);

        if (item is null)
        {
            return NotFound(ApiResponse<object>.Fail("Inventory item not found.", HttpContext.TraceIdentifier));
        }

        return Ok(ApiResponse<object>.Ok(item, "Inventory item loaded.", HttpContext.TraceIdentifier));
    }

    [HttpPut("{publicId:guid}")]
    [HasPermission("Inventory.Edit")]
    public async Task<IActionResult> UpdateAsync(Guid publicId, [FromBody] InventoryUpdateRequest request, CancellationToken cancellationToken)
    {
        Domain.Entities.InventoryItem? item = await _dbContext.InventoryItems.FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);
        if (item is null)
        {
            return NotFound(ApiResponse<object>.Fail("Inventory item not found.", HttpContext.TraceIdentifier));
        }

        int delta = request.QuantityOnHand - item.QuantityOnHand;
        if (delta != 0)
        {
            try
            {
                await _inventoryService.AdjustStockAsync(
                    item.WarehouseId,
                    item.ProductId,
                    delta,
                    new StockMovementContext(
                        InventoryTransactionType.ManualUpdate,
                        "Inventory",
                        item.PublicId.ToString(),
                        "Manual quantity update",
                        CreatedByUserId: User.GetUserId()),
                    cancellationToken);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse<object>.Fail(ex.Message, HttpContext.TraceIdentifier));
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(null, "Inventory updated.", HttpContext.TraceIdentifier));
    }

    [HttpDelete("{publicId:guid}")]
    [HasPermission("Inventory.Delete")]
    public async Task<IActionResult> DeleteAsync(Guid publicId, CancellationToken cancellationToken)
    {
        Domain.Entities.InventoryItem? item = await _dbContext.InventoryItems.FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);
        if (item is null)
        {
            return NotFound(ApiResponse<object>.Fail("Inventory item not found.", HttpContext.TraceIdentifier));
        }

        item.ApplyDeleted(User);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(null, "Inventory item deleted.", HttpContext.TraceIdentifier));
    }
}

public sealed class InventoryCreateRequest
{
    public Guid WarehousePublicId { get; set; }
    public Guid ProductPublicId { get; set; }
    public int QuantityOnHand { get; set; }
}

public sealed class InventoryUpdateRequest
{
    public int QuantityOnHand { get; set; }
}
