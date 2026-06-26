using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WarehouseHub.API.Extensions;
using WarehouseHub.API.Models.v1;
using WarehouseHub.Domain.Entities;
using WarehouseHub.Domain.Enums;
using WarehouseHub.Infrastructure.Persistence;
using WarehouseHub.Infrastructure.Services;
using WarehouseHub.Shared.Contracts;

namespace WarehouseHub.API.Controllers.v1;

/// <summary>
/// Stock adjustment endpoints.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/stock-adjustments")]
public sealed class StockAdjustmentsController : ControllerBase
{
    private readonly WarehouseHubDbContext _dbContext;
    private readonly InventoryService _inventoryService;

    public StockAdjustmentsController(WarehouseHubDbContext dbContext, InventoryService inventoryService)
    {
        _dbContext = dbContext;
        _inventoryService = inventoryService;
    }

    [HttpGet]
    [HasPermission("Inventory.View")]
    public async Task<IActionResult> GetAsync([FromQuery] PaginationRequest request, CancellationToken cancellationToken)
    {
        IQueryable<StockAdjustment> query = _dbContext.StockAdjustments.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            query = query.Where(x => x.AdjustmentNumber.Contains(request.Search) || x.Reason.Contains(request.Search));
        }

        int total = await query.CountAsync(cancellationToken);
        var rows = await (from a in query
                          join w in _dbContext.Warehouses on a.WarehouseId equals w.Id
                          orderby a.AdjustmentDate descending
                          select new
                          {
                              a.PublicId,
                              a.AdjustmentNumber,
                              WarehouseName = w.Name,
                              a.Reason,
                              a.Status,
                              a.AdjustmentDate,
                              LineCount = a.Lines.Count,
                              a.CreatedDate,
                              a.CreatedByUserId,
                              a.UpdatedDate,
                              a.UpdatedByUserId,
                          })
                          .Skip((request.PageNumber - 1) * request.PageSize)
                          .Take(request.PageSize)
                          .ToListAsync(cancellationToken);

        var names = await _dbContext.ResolveNamesAsync(
            rows.SelectMany(x => new int?[] { x.CreatedByUserId, x.UpdatedByUserId }),
            cancellationToken);

        var items = rows.Select(x => new
        {
            x.PublicId,
            x.AdjustmentNumber,
            x.WarehouseName,
            x.Reason,
            x.Status,
            x.AdjustmentDate,
            x.LineCount,
            x.CreatedDate,
            CreatedBy = AuditUserResolver.ResolveName(names, x.CreatedByUserId),
            x.UpdatedDate,
            UpdatedBy = AuditUserResolver.ResolveName(names, x.UpdatedByUserId),
        }).ToList();

        return Ok(ApiResponse<PagedResult<object>>.Ok(
            new PagedResult<object> { Items = items, PageNumber = request.PageNumber, PageSize = request.PageSize, TotalCount = total },
            "Stock adjustments loaded.",
            HttpContext.TraceIdentifier));
    }

    [HttpPost]
    [HasPermission("Inventory.Create")]
    public async Task<IActionResult> CreateAsync([FromBody] StockAdjustmentCreateRequest request, CancellationToken cancellationToken)
    {
        int? warehouseId = await _dbContext.Warehouses.Where(x => x.PublicId == request.WarehousePublicId).Select(x => (int?)x.Id).FirstOrDefaultAsync(cancellationToken);
        if (warehouseId is null)
        {
            return NotFound(ApiResponse<object>.Fail("Warehouse not found.", HttpContext.TraceIdentifier));
        }

        List<StockAdjustmentLine> lines = new();
        foreach (StockAdjustmentLineRequest line in request.Lines)
        {
            int? productId = await _dbContext.Products.Where(x => x.PublicId == line.ProductPublicId).Select(x => (int?)x.Id).FirstOrDefaultAsync(cancellationToken);
            if (productId is null)
            {
                return NotFound(ApiResponse<object>.Fail("Product not found.", HttpContext.TraceIdentifier));
            }

            lines.Add(new StockAdjustmentLine { ProductId = productId.Value, QuantityChange = line.QuantityChange });
        }

        StockAdjustment adjustment = new()
        {
            AdjustmentNumber = $"ADJ-{DateTime.UtcNow:yyyyMMddHHmmss}",
            WarehouseId = warehouseId.Value,
            Reason = request.Reason,
            Status = DocumentStatus.Pending,
            AdjustmentDate = DateTime.UtcNow,
            Lines = lines,
        };
        adjustment.ApplyCreated(User);

        _dbContext.StockAdjustments.Add(adjustment);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(new { adjustment.PublicId, adjustment.AdjustmentNumber }, "Stock adjustment created.", HttpContext.TraceIdentifier));
    }

    [HttpPost("{publicId:guid}/complete")]
    [HasPermission("Inventory.Approve")]
    public async Task<IActionResult> CompleteAsync(Guid publicId, CancellationToken cancellationToken)
    {
        StockAdjustment? adjustment = await _dbContext.StockAdjustments
            .Include(x => x.Lines)
            .FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);

        if (adjustment is null)
        {
            return NotFound(ApiResponse<object>.Fail("Stock adjustment not found.", HttpContext.TraceIdentifier));
        }

        if (adjustment.Status == DocumentStatus.Completed)
        {
            return BadRequest(ApiResponse<object>.Fail("Adjustment already completed.", HttpContext.TraceIdentifier));
        }

        if (adjustment.Status != DocumentStatus.Pending)
        {
            return BadRequest(ApiResponse<object>.Fail("Only pending adjustments can be completed.", HttpContext.TraceIdentifier));
        }

        if (adjustment.Lines.Count == 0)
        {
            return BadRequest(ApiResponse<object>.Fail("Adjustment has no line items.", HttpContext.TraceIdentifier));
        }

        try
        {
            foreach (StockAdjustmentLine line in adjustment.Lines)
            {
                await _inventoryService.AdjustStockAsync(
                    adjustment.WarehouseId,
                    line.ProductId,
                    line.QuantityChange,
                    new StockMovementContext(
                        InventoryTransactionType.Adjustment,
                        "StockAdjustment",
                        adjustment.AdjustmentNumber,
                        adjustment.Reason,
                        CreatedByUserId: User.GetUserId()),
                    cancellationToken);
            }
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<object>.Fail(ex.Message, HttpContext.TraceIdentifier));
        }

        adjustment.Status = DocumentStatus.Completed;
        adjustment.ApplyUpdated(User);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(null, "Stock adjustment completed.", HttpContext.TraceIdentifier));
    }

    [HttpPut("{publicId:guid}")]
    [HasPermission("Inventory.Edit")]
    public async Task<IActionResult> UpdateAsync(Guid publicId, [FromBody] StockAdjustmentCreateRequest request, CancellationToken cancellationToken)
    {
        StockAdjustment? adjustment = await _dbContext.StockAdjustments.Include(x => x.Lines).FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);
        if (adjustment is null)
        {
            return NotFound(ApiResponse<object>.Fail("Stock adjustment not found.", HttpContext.TraceIdentifier));
        }

        if (adjustment.Status != DocumentStatus.Pending)
        {
            return BadRequest(ApiResponse<object>.Fail("Only pending adjustments can be edited.", HttpContext.TraceIdentifier));
        }

        int? warehouseId = await _dbContext.Warehouses.Where(x => x.PublicId == request.WarehousePublicId).Select(x => (int?)x.Id).FirstOrDefaultAsync(cancellationToken);
        if (warehouseId is null)
        {
            return NotFound(ApiResponse<object>.Fail("Warehouse not found.", HttpContext.TraceIdentifier));
        }

        List<StockAdjustmentLine> lines = new();
        foreach (StockAdjustmentLineRequest line in request.Lines)
        {
            int? productId = await _dbContext.Products.Where(x => x.PublicId == line.ProductPublicId).Select(x => (int?)x.Id).FirstOrDefaultAsync(cancellationToken);
            if (productId is null)
            {
                return NotFound(ApiResponse<object>.Fail("Product not found.", HttpContext.TraceIdentifier));
            }

            lines.Add(new StockAdjustmentLine { ProductId = productId.Value, QuantityChange = line.QuantityChange });
        }

        _dbContext.StockAdjustmentLines.RemoveRange(adjustment.Lines);
        adjustment.Lines = lines;
        adjustment.WarehouseId = warehouseId.Value;
        adjustment.Reason = request.Reason;
        adjustment.ApplyUpdated(User);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(null, "Stock adjustment updated.", HttpContext.TraceIdentifier));
    }

    [HttpDelete("{publicId:guid}")]
    [HasPermission("Inventory.Delete")]
    public async Task<IActionResult> DeleteAsync(Guid publicId, CancellationToken cancellationToken)
    {
        StockAdjustment? adjustment = await _dbContext.StockAdjustments.FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);
        if (adjustment is null)
        {
            return NotFound(ApiResponse<object>.Fail("Stock adjustment not found.", HttpContext.TraceIdentifier));
        }

        if (adjustment.Status != DocumentStatus.Pending)
        {
            return BadRequest(ApiResponse<object>.Fail("Only pending adjustments can be deleted.", HttpContext.TraceIdentifier));
        }

        adjustment.ApplyDeleted(User);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(null, "Stock adjustment deleted.", HttpContext.TraceIdentifier));
    }
}

public sealed class StockAdjustmentCreateRequest
{
    public Guid WarehousePublicId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public List<StockAdjustmentLineRequest> Lines { get; set; } = new();
}

public sealed class StockAdjustmentLineRequest
{
    public Guid ProductPublicId { get; set; }
    public int QuantityChange { get; set; }
}
