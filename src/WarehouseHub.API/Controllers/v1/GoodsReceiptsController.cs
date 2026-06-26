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
/// Goods receipt endpoints.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/goods-receipts")]
public sealed class GoodsReceiptsController : ControllerBase
{
    private readonly WarehouseHubDbContext _dbContext;
    private readonly InventoryService _inventoryService;

    public GoodsReceiptsController(WarehouseHubDbContext dbContext, InventoryService inventoryService)
    {
        _dbContext = dbContext;
        _inventoryService = inventoryService;
    }

    [HttpGet]
    [HasPermission("GoodsReceipt.View")]
    public async Task<IActionResult> GetAsync([FromQuery] PaginationRequest request, CancellationToken cancellationToken)
    {
        IQueryable<GoodsReceipt> query = _dbContext.GoodsReceipts.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            query = query.Where(x => x.ReceiptNumber.Contains(request.Search));
        }

        int total = await query.CountAsync(cancellationToken);
        var rows = await (from gr in query
                          join w in _dbContext.Warehouses on gr.WarehouseId equals w.Id
                          orderby gr.ReceivedDate descending
                          select new
                          {
                              gr.PublicId,
                              gr.ReceiptNumber,
                              WarehouseName = w.Name,
                              gr.Status,
                              gr.ReceivedDate,
                              LineCount = gr.Lines.Count,
                              gr.CreatedDate,
                              gr.CreatedByUserId,
                              gr.UpdatedDate,
                              gr.UpdatedByUserId,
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
            x.ReceiptNumber,
            x.WarehouseName,
            x.Status,
            x.ReceivedDate,
            x.LineCount,
            x.CreatedDate,
            CreatedBy = AuditUserResolver.ResolveName(names, x.CreatedByUserId),
            x.UpdatedDate,
            UpdatedBy = AuditUserResolver.ResolveName(names, x.UpdatedByUserId),
        }).ToList();

        return Ok(ApiResponse<PagedResult<object>>.Ok(
            new PagedResult<object> { Items = items, PageNumber = request.PageNumber, PageSize = request.PageSize, TotalCount = total },
            "Goods receipts loaded.",
            HttpContext.TraceIdentifier));
    }

    [HttpPost]
    [HasPermission("GoodsReceipt.Create")]
    public async Task<IActionResult> CreateAsync([FromBody] GoodsReceiptCreateRequest request, CancellationToken cancellationToken)
    {
        int? warehouseId = await _dbContext.Warehouses.Where(x => x.PublicId == request.WarehousePublicId).Select(x => (int?)x.Id).FirstOrDefaultAsync(cancellationToken);
        if (warehouseId is null)
        {
            return NotFound(ApiResponse<object>.Fail("Warehouse not found.", HttpContext.TraceIdentifier));
        }

        int? purchaseOrderId = null;
        if (request.PurchaseOrderPublicId.HasValue)
        {
            purchaseOrderId = await _dbContext.PurchaseOrders
                .Where(x => x.PublicId == request.PurchaseOrderPublicId.Value)
                .Select(x => (int?)x.Id)
                .FirstOrDefaultAsync(cancellationToken);
        }

        List<GoodsReceiptLine> lines = new();
        foreach (GoodsReceiptLineRequest line in request.Lines)
        {
            int? productId = await _dbContext.Products.Where(x => x.PublicId == line.ProductPublicId).Select(x => (int?)x.Id).FirstOrDefaultAsync(cancellationToken);
            if (productId is null)
            {
                return NotFound(ApiResponse<object>.Fail("Product not found.", HttpContext.TraceIdentifier));
            }

            lines.Add(new GoodsReceiptLine { ProductId = productId.Value, Quantity = line.Quantity });
        }

        GoodsReceipt receipt = new()
        {
            ReceiptNumber = $"GR-{DateTime.UtcNow:yyyyMMddHHmmss}",
            PurchaseOrderId = purchaseOrderId,
            WarehouseId = warehouseId.Value,
            Status = DocumentStatus.Pending,
            ReceivedDate = DateTime.UtcNow,
            Lines = lines,
        };
        receipt.ApplyCreated(User);

        _dbContext.GoodsReceipts.Add(receipt);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(new { receipt.PublicId, receipt.ReceiptNumber }, "Goods receipt created.", HttpContext.TraceIdentifier));
    }

    [HttpPost("{publicId:guid}/complete")]
    [HasPermission("GoodsReceipt.Approve")]
    public async Task<IActionResult> CompleteAsync(Guid publicId, CancellationToken cancellationToken)
    {
        GoodsReceipt? receipt = await _dbContext.GoodsReceipts
            .Include(x => x.Lines)
            .FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);

        if (receipt is null)
        {
            return NotFound(ApiResponse<object>.Fail("Goods receipt not found.", HttpContext.TraceIdentifier));
        }

        if (receipt.Status == DocumentStatus.Completed)
        {
            return BadRequest(ApiResponse<object>.Fail("Goods receipt already completed.", HttpContext.TraceIdentifier));
        }

        if (receipt.Status != DocumentStatus.Pending)
        {
            return BadRequest(ApiResponse<object>.Fail("Only pending goods receipts can be completed.", HttpContext.TraceIdentifier));
        }

        if (receipt.Lines.Count == 0)
        {
            return BadRequest(ApiResponse<object>.Fail("Goods receipt has no line items.", HttpContext.TraceIdentifier));
        }

        foreach (GoodsReceiptLine line in receipt.Lines)
        {
            await _inventoryService.AdjustStockAsync(
                receipt.WarehouseId,
                line.ProductId,
                line.Quantity,
                new StockMovementContext(
                    InventoryTransactionType.GoodsReceipt,
                    "GoodsReceipt",
                    receipt.ReceiptNumber,
                    "Received via goods receipt",
                    CreatedByUserId: User.GetUserId()),
                cancellationToken);

            if (receipt.PurchaseOrderId.HasValue)
            {
                PurchaseOrderLine? poLine = await _dbContext.PurchaseOrderLines
                    .FirstOrDefaultAsync(x => x.PurchaseOrderId == receipt.PurchaseOrderId && x.ProductId == line.ProductId, cancellationToken);
                if (poLine is not null)
                {
                    poLine.ReceivedQuantity += line.Quantity;
                }
            }
        }

        receipt.Status = DocumentStatus.Completed;
        receipt.ApplyUpdated(User);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(null, "Goods receipt completed and stock updated.", HttpContext.TraceIdentifier));
    }

    [HttpPut("{publicId:guid}")]
    [HasPermission("GoodsReceipt.Edit")]
    public async Task<IActionResult> UpdateAsync(Guid publicId, [FromBody] GoodsReceiptCreateRequest request, CancellationToken cancellationToken)
    {
        GoodsReceipt? receipt = await _dbContext.GoodsReceipts.Include(x => x.Lines).FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);
        if (receipt is null)
        {
            return NotFound(ApiResponse<object>.Fail("Goods receipt not found.", HttpContext.TraceIdentifier));
        }

        if (receipt.Status != DocumentStatus.Pending)
        {
            return BadRequest(ApiResponse<object>.Fail("Only pending goods receipts can be edited.", HttpContext.TraceIdentifier));
        }

        int? warehouseId = await _dbContext.Warehouses.Where(x => x.PublicId == request.WarehousePublicId).Select(x => (int?)x.Id).FirstOrDefaultAsync(cancellationToken);
        if (warehouseId is null)
        {
            return NotFound(ApiResponse<object>.Fail("Warehouse not found.", HttpContext.TraceIdentifier));
        }

        int? purchaseOrderId = null;
        if (request.PurchaseOrderPublicId.HasValue)
        {
            purchaseOrderId = await _dbContext.PurchaseOrders
                .Where(x => x.PublicId == request.PurchaseOrderPublicId.Value)
                .Select(x => (int?)x.Id)
                .FirstOrDefaultAsync(cancellationToken);
        }

        List<GoodsReceiptLine> lines = new();
        foreach (GoodsReceiptLineRequest line in request.Lines)
        {
            int? productId = await _dbContext.Products.Where(x => x.PublicId == line.ProductPublicId).Select(x => (int?)x.Id).FirstOrDefaultAsync(cancellationToken);
            if (productId is null)
            {
                return NotFound(ApiResponse<object>.Fail("Product not found.", HttpContext.TraceIdentifier));
            }

            lines.Add(new GoodsReceiptLine { ProductId = productId.Value, Quantity = line.Quantity });
        }

        _dbContext.GoodsReceiptLines.RemoveRange(receipt.Lines);
        receipt.Lines = lines;
        receipt.WarehouseId = warehouseId.Value;
        receipt.PurchaseOrderId = purchaseOrderId;
        receipt.ApplyUpdated(User);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(null, "Goods receipt updated.", HttpContext.TraceIdentifier));
    }

    [HttpDelete("{publicId:guid}")]
    [HasPermission("GoodsReceipt.Delete")]
    public async Task<IActionResult> DeleteAsync(Guid publicId, CancellationToken cancellationToken)
    {
        GoodsReceipt? receipt = await _dbContext.GoodsReceipts.FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);
        if (receipt is null)
        {
            return NotFound(ApiResponse<object>.Fail("Goods receipt not found.", HttpContext.TraceIdentifier));
        }

        if (receipt.Status != DocumentStatus.Pending)
        {
            return BadRequest(ApiResponse<object>.Fail("Only pending goods receipts can be deleted.", HttpContext.TraceIdentifier));
        }

        receipt.ApplyDeleted(User);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(null, "Goods receipt deleted.", HttpContext.TraceIdentifier));
    }
}

public sealed class GoodsReceiptCreateRequest
{
    public Guid? PurchaseOrderPublicId { get; set; }
    public Guid WarehousePublicId { get; set; }
    public List<GoodsReceiptLineRequest> Lines { get; set; } = new();
}

public sealed class GoodsReceiptLineRequest
{
    public Guid ProductPublicId { get; set; }
    public int Quantity { get; set; }
}
