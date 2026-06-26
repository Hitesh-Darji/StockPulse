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
/// Stock transfer endpoints.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/stock-transfers")]
public sealed class StockTransfersController : ControllerBase
{
    private readonly WarehouseHubDbContext _dbContext;
    private readonly InventoryService _inventoryService;
    private readonly StockValidationService _stockValidation;

    public StockTransfersController(
        WarehouseHubDbContext dbContext,
        InventoryService inventoryService,
        StockValidationService stockValidation)
    {
        _dbContext = dbContext;
        _inventoryService = inventoryService;
        _stockValidation = stockValidation;
    }

    [HttpGet]
    [HasPermission("Transfer.View")]
    public async Task<IActionResult> GetAsync([FromQuery] PaginationRequest request, CancellationToken cancellationToken)
    {
        IQueryable<StockTransfer> query = _dbContext.StockTransfers.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            query = query.Where(x => x.TransferNumber.Contains(request.Search));
        }

        int total = await query.CountAsync(cancellationToken);
        var rows = await (from t in query
                          join fw in _dbContext.Warehouses on t.FromWarehouseId equals fw.Id
                          join tw in _dbContext.Warehouses on t.ToWarehouseId equals tw.Id
                          orderby t.RequestDate descending
                          select new
                          {
                              t.PublicId,
                              t.TransferNumber,
                              FromWarehouse = fw.Name,
                              ToWarehouse = tw.Name,
                              t.Status,
                              t.RequestDate,
                              LineCount = t.Lines.Count,
                              t.CreatedDate,
                              t.CreatedByUserId,
                              t.UpdatedDate,
                              t.UpdatedByUserId,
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
            x.TransferNumber,
            x.FromWarehouse,
            x.ToWarehouse,
            x.Status,
            x.RequestDate,
            x.LineCount,
            x.CreatedDate,
            CreatedBy = AuditUserResolver.ResolveName(names, x.CreatedByUserId),
            x.UpdatedDate,
            UpdatedBy = AuditUserResolver.ResolveName(names, x.UpdatedByUserId),
        }).ToList();

        return Ok(ApiResponse<PagedResult<object>>.Ok(
            new PagedResult<object> { Items = items, PageNumber = request.PageNumber, PageSize = request.PageSize, TotalCount = total },
            "Stock transfers loaded.",
            HttpContext.TraceIdentifier));
    }

    [HttpPost]
    [HasPermission("Transfer.Create")]
    public async Task<IActionResult> CreateAsync([FromBody] StockTransferCreateRequest request, CancellationToken cancellationToken)
    {
        int? fromId = await _dbContext.Warehouses.Where(x => x.PublicId == request.FromWarehousePublicId).Select(x => (int?)x.Id).FirstOrDefaultAsync(cancellationToken);
        int? toId = await _dbContext.Warehouses.Where(x => x.PublicId == request.ToWarehousePublicId).Select(x => (int?)x.Id).FirstOrDefaultAsync(cancellationToken);
        if (fromId is null || toId is null)
        {
            return NotFound(ApiResponse<object>.Fail("Warehouse not found.", HttpContext.TraceIdentifier));
        }

        if (fromId == toId)
        {
            return BadRequest(ApiResponse<object>.Fail("Source and destination warehouses must differ.", HttpContext.TraceIdentifier));
        }

        List<StockTransferLine> lines = new();
        foreach (StockTransferLineRequest line in request.Lines)
        {
            int? productId = await _dbContext.Products.Where(x => x.PublicId == line.ProductPublicId).Select(x => (int?)x.Id).FirstOrDefaultAsync(cancellationToken);
            if (productId is null)
            {
                return NotFound(ApiResponse<object>.Fail("Product not found.", HttpContext.TraceIdentifier));
            }

            lines.Add(new StockTransferLine { ProductId = productId.Value, Quantity = line.Quantity });
        }

        if (lines.Count == 0)
        {
            return BadRequest(ApiResponse<object>.Fail("At least one line item is required.", HttpContext.TraceIdentifier));
        }

        StockTransfer transfer = new()
        {
            TransferNumber = $"TRF-{DateTime.UtcNow:yyyyMMddHHmmss}",
            FromWarehouseId = fromId.Value,
            ToWarehouseId = toId.Value,
            Status = DocumentStatus.Pending,
            RequestDate = DateTime.UtcNow,
            Lines = lines,
        };
        transfer.ApplyCreated(User);

        _dbContext.StockTransfers.Add(transfer);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(new { transfer.PublicId, transfer.TransferNumber }, "Transfer request submitted — awaiting supervisor approval.", HttpContext.TraceIdentifier));
    }

    [HttpPost("{publicId:guid}/approve")]
    [HasPermission("Transfer.Approve")]
    public async Task<IActionResult> ApproveAsync(Guid publicId, CancellationToken cancellationToken)
    {
        StockTransfer? transfer = await _dbContext.StockTransfers
            .Include(x => x.Lines)
            .FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);

        if (transfer is null)
        {
            return NotFound(ApiResponse<object>.Fail("Stock transfer not found.", HttpContext.TraceIdentifier));
        }

        if (transfer.Status != DocumentStatus.Pending)
        {
            return BadRequest(ApiResponse<object>.Fail("Only pending transfers can be approved.", HttpContext.TraceIdentifier));
        }

        if (transfer.Lines.Count == 0)
        {
            return BadRequest(ApiResponse<object>.Fail("Transfer has no line items.", HttpContext.TraceIdentifier));
        }

        (bool ok, string message) = await _stockValidation.ValidateSufficientStockAsync(
            transfer.FromWarehouseId,
            transfer.Lines.Select(x => (x.ProductId, x.Quantity)).ToList(),
            cancellationToken);

        if (!ok)
        {
            return BadRequest(ApiResponse<object>.Fail(message, HttpContext.TraceIdentifier));
        }

        transfer.Status = DocumentStatus.Approved;
        transfer.ApplyUpdated(User);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(null, "Transfer approved — ready to complete and move stock.", HttpContext.TraceIdentifier));
    }

    [HttpPost("{publicId:guid}/reject")]
    [HasPermission("Transfer.Approve")]
    public async Task<IActionResult> RejectAsync(Guid publicId, CancellationToken cancellationToken)
    {
        StockTransfer? transfer = await _dbContext.StockTransfers.FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);
        if (transfer is null)
        {
            return NotFound(ApiResponse<object>.Fail("Stock transfer not found.", HttpContext.TraceIdentifier));
        }

        if (transfer.Status != DocumentStatus.Pending)
        {
            return BadRequest(ApiResponse<object>.Fail("Only pending transfers can be rejected.", HttpContext.TraceIdentifier));
        }

        transfer.Status = DocumentStatus.Cancelled;
        transfer.ApplyUpdated(User);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(null, "Transfer rejected and cancelled.", HttpContext.TraceIdentifier));
    }

    [HttpPost("{publicId:guid}/complete")]
    [HasPermission("Transfer.Approve")]
    public async Task<IActionResult> CompleteAsync(Guid publicId, CancellationToken cancellationToken)
    {
        StockTransfer? transfer = await _dbContext.StockTransfers
            .Include(x => x.Lines)
            .FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);

        if (transfer is null)
        {
            return NotFound(ApiResponse<object>.Fail("Stock transfer not found.", HttpContext.TraceIdentifier));
        }

        if (transfer.Status == DocumentStatus.Completed)
        {
            return BadRequest(ApiResponse<object>.Fail("Transfer already completed.", HttpContext.TraceIdentifier));
        }

        if (transfer.Status == DocumentStatus.Pending)
        {
            return BadRequest(ApiResponse<object>.Fail("Approve the transfer before completing stock movement.", HttpContext.TraceIdentifier));
        }

        if (transfer.Status != DocumentStatus.Approved)
        {
            return BadRequest(ApiResponse<object>.Fail("Only approved transfers can be completed.", HttpContext.TraceIdentifier));
        }

        (bool ok, string message) = await _stockValidation.ValidateSufficientStockAsync(
            transfer.FromWarehouseId,
            transfer.Lines.Select(x => (x.ProductId, x.Quantity)).ToList(),
            cancellationToken);

        if (!ok)
        {
            return BadRequest(ApiResponse<object>.Fail(message, HttpContext.TraceIdentifier));
        }

        int? userId = User.GetUserId();
        try
        {
            foreach (StockTransferLine line in transfer.Lines)
            {
                await _inventoryService.AdjustStockAsync(
                    transfer.FromWarehouseId,
                    line.ProductId,
                    -line.Quantity,
                    new StockMovementContext(
                        InventoryTransactionType.TransferOut,
                        "StockTransfer",
                        transfer.TransferNumber,
                        "Transfer out to destination warehouse",
                        CreatedByUserId: userId),
                    cancellationToken);
                await _inventoryService.AdjustStockAsync(
                    transfer.ToWarehouseId,
                    line.ProductId,
                    line.Quantity,
                    new StockMovementContext(
                        InventoryTransactionType.TransferIn,
                        "StockTransfer",
                        transfer.TransferNumber,
                        "Transfer in from source warehouse",
                        CreatedByUserId: userId),
                    cancellationToken);
            }
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<object>.Fail(ex.Message, HttpContext.TraceIdentifier));
        }

        transfer.Status = DocumentStatus.Completed;
        transfer.ApplyUpdated(User);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(null, "Transfer completed — stock moved between locations.", HttpContext.TraceIdentifier));
    }

    [HttpPut("{publicId:guid}")]
    [HasPermission("Transfer.Edit")]
    public async Task<IActionResult> UpdateAsync(Guid publicId, [FromBody] StockTransferCreateRequest request, CancellationToken cancellationToken)
    {
        StockTransfer? transfer = await _dbContext.StockTransfers.Include(x => x.Lines).FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);
        if (transfer is null)
        {
            return NotFound(ApiResponse<object>.Fail("Stock transfer not found.", HttpContext.TraceIdentifier));
        }

        if (transfer.Status != DocumentStatus.Pending)
        {
            return BadRequest(ApiResponse<object>.Fail("Only pending transfers can be edited.", HttpContext.TraceIdentifier));
        }

        int? fromId = await _dbContext.Warehouses.Where(x => x.PublicId == request.FromWarehousePublicId).Select(x => (int?)x.Id).FirstOrDefaultAsync(cancellationToken);
        int? toId = await _dbContext.Warehouses.Where(x => x.PublicId == request.ToWarehousePublicId).Select(x => (int?)x.Id).FirstOrDefaultAsync(cancellationToken);
        if (fromId is null || toId is null)
        {
            return NotFound(ApiResponse<object>.Fail("Warehouse not found.", HttpContext.TraceIdentifier));
        }

        if (fromId == toId)
        {
            return BadRequest(ApiResponse<object>.Fail("Source and destination warehouses must differ.", HttpContext.TraceIdentifier));
        }

        List<StockTransferLine> lines = new();
        foreach (StockTransferLineRequest line in request.Lines)
        {
            int? productId = await _dbContext.Products.Where(x => x.PublicId == line.ProductPublicId).Select(x => (int?)x.Id).FirstOrDefaultAsync(cancellationToken);
            if (productId is null)
            {
                return NotFound(ApiResponse<object>.Fail("Product not found.", HttpContext.TraceIdentifier));
            }

            lines.Add(new StockTransferLine { ProductId = productId.Value, Quantity = line.Quantity });
        }

        if (lines.Count == 0)
        {
            return BadRequest(ApiResponse<object>.Fail("At least one line item is required.", HttpContext.TraceIdentifier));
        }

        _dbContext.StockTransferLines.RemoveRange(transfer.Lines);
        transfer.Lines = lines;
        transfer.FromWarehouseId = fromId.Value;
        transfer.ToWarehouseId = toId.Value;
        transfer.ApplyUpdated(User);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(null, "Stock transfer updated.", HttpContext.TraceIdentifier));
    }

    [HttpDelete("{publicId:guid}")]
    [HasPermission("Transfer.Delete")]
    public async Task<IActionResult> DeleteAsync(Guid publicId, CancellationToken cancellationToken)
    {
        StockTransfer? transfer = await _dbContext.StockTransfers.FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);
        if (transfer is null)
        {
            return NotFound(ApiResponse<object>.Fail("Stock transfer not found.", HttpContext.TraceIdentifier));
        }

        if (transfer.Status != DocumentStatus.Pending)
        {
            return BadRequest(ApiResponse<object>.Fail("Only pending transfers can be cancelled.", HttpContext.TraceIdentifier));
        }

        transfer.ApplyDeleted(User);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(null, "Stock transfer cancelled.", HttpContext.TraceIdentifier));
    }
}

public sealed class StockTransferCreateRequest
{
    public Guid FromWarehousePublicId { get; set; }
    public Guid ToWarehousePublicId { get; set; }
    public List<StockTransferLineRequest> Lines { get; set; } = new();
}

public sealed class StockTransferLineRequest
{
    public Guid ProductPublicId { get; set; }
    public int Quantity { get; set; }
}
