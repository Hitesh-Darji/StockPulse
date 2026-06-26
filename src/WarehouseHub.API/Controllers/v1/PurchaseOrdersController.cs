using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WarehouseHub.API.Extensions;
using WarehouseHub.API.Models.v1;
using WarehouseHub.Domain.Entities;
using WarehouseHub.Domain.Enums;
using WarehouseHub.Infrastructure.Persistence;
using WarehouseHub.Shared.Contracts;

namespace WarehouseHub.API.Controllers.v1;

/// <summary>
/// Purchase order endpoints.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/purchase-orders")]
public sealed class PurchaseOrdersController : ControllerBase
{
    private readonly WarehouseHubDbContext _dbContext;

    public PurchaseOrdersController(WarehouseHubDbContext dbContext) => _dbContext = dbContext;

    [HttpGet]
    [HasPermission("Purchase.View")]
    public async Task<IActionResult> GetAsync([FromQuery] PaginationRequest request, CancellationToken cancellationToken)
    {
        IQueryable<PurchaseOrder> query = _dbContext.PurchaseOrders.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            query = query.Where(x => x.OrderNumber.Contains(request.Search));
        }

        int total = await query.CountAsync(cancellationToken);
        var rows = await (from po in query
                          join s in _dbContext.Suppliers on po.SupplierId equals s.Id
                          join w in _dbContext.Warehouses on po.WarehouseId equals w.Id
                          orderby po.OrderDate descending
                          select new
                          {
                              po.PublicId,
                              po.OrderNumber,
                              SupplierName = s.Name,
                              WarehouseName = w.Name,
                              po.Status,
                              po.OrderDate,
                              po.TotalAmount,
                              LineCount = po.Lines.Count,
                              po.CreatedDate,
                              po.CreatedByUserId,
                              po.UpdatedDate,
                              po.UpdatedByUserId,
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
            x.OrderNumber,
            x.SupplierName,
            x.WarehouseName,
            x.Status,
            x.OrderDate,
            x.TotalAmount,
            x.LineCount,
            x.CreatedDate,
            CreatedBy = AuditUserResolver.ResolveName(names, x.CreatedByUserId),
            x.UpdatedDate,
            UpdatedBy = AuditUserResolver.ResolveName(names, x.UpdatedByUserId),
        }).ToList();

        return Ok(ApiResponse<PagedResult<object>>.Ok(
            new PagedResult<object> { Items = items, PageNumber = request.PageNumber, PageSize = request.PageSize, TotalCount = total },
            "Purchase orders loaded.",
            HttpContext.TraceIdentifier));
    }

    [HttpGet("{publicId:guid}")]
    [HasPermission("Purchase.View")]
    public async Task<IActionResult> GetByIdAsync(Guid publicId, CancellationToken cancellationToken)
    {
        PurchaseOrder? po = await _dbContext.PurchaseOrders.AsNoTracking()
            .Include(x => x.Lines)
            .FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);

        if (po is null)
        {
            return NotFound(ApiResponse<object>.Fail("Purchase order not found.", HttpContext.TraceIdentifier));
        }

        var supplier = await _dbContext.Suppliers.AsNoTracking().Where(x => x.Id == po.SupplierId).Select(x => new { x.PublicId, x.Name }).FirstAsync(cancellationToken);
        var warehouse = await _dbContext.Warehouses.AsNoTracking().Where(x => x.Id == po.WarehouseId).Select(x => new { x.PublicId, x.Name }).FirstAsync(cancellationToken);
        var productMap = await _dbContext.Products.AsNoTracking().ToDictionaryAsync(x => x.Id, x => new { x.PublicId, x.Name }, cancellationToken);

        var result = new
        {
            po.PublicId,
            po.OrderNumber,
            po.Status,
            SupplierPublicId = supplier.PublicId,
            WarehousePublicId = warehouse.PublicId,
            SupplierName = supplier.Name,
            WarehouseName = warehouse.Name,
            po.TotalAmount,
            Lines = po.Lines.Select(l => new
            {
                ProductPublicId = productMap[l.ProductId].PublicId,
                ProductName = productMap[l.ProductId].Name,
                l.Quantity,
                l.UnitPrice
            }).ToList()
        };

        return Ok(ApiResponse<object>.Ok(result, "Purchase order loaded.", HttpContext.TraceIdentifier));
    }

    [HttpPost]
    [HasPermission("Purchase.Create")]
    public async Task<IActionResult> CreateAsync([FromBody] PurchaseOrderCreateRequest request, CancellationToken cancellationToken)
    {
        int? supplierId = await _dbContext.Suppliers.Where(x => x.PublicId == request.SupplierPublicId).Select(x => (int?)x.Id).FirstOrDefaultAsync(cancellationToken);
        int? warehouseId = await _dbContext.Warehouses.Where(x => x.PublicId == request.WarehousePublicId).Select(x => (int?)x.Id).FirstOrDefaultAsync(cancellationToken);
        if (supplierId is null || warehouseId is null)
        {
            return NotFound(ApiResponse<object>.Fail("Supplier or warehouse not found.", HttpContext.TraceIdentifier));
        }

        List<PurchaseOrderLine> lines = new();
        decimal total = 0;
        foreach (PurchaseOrderLineRequest line in request.Lines)
        {
            int? productId = await _dbContext.Products.Where(x => x.PublicId == line.ProductPublicId).Select(x => (int?)x.Id).FirstOrDefaultAsync(cancellationToken);
            if (productId is null)
            {
                return NotFound(ApiResponse<object>.Fail("Product not found.", HttpContext.TraceIdentifier));
            }

            lines.Add(new PurchaseOrderLine { ProductId = productId.Value, Quantity = line.Quantity, UnitPrice = line.UnitPrice });
            total += line.Quantity * line.UnitPrice;
        }

        string orderNumber = $"PO-{DateTime.UtcNow:yyyyMMddHHmmss}";
        PurchaseOrder order = new()
        {
            OrderNumber = orderNumber,
            SupplierId = supplierId.Value,
            WarehouseId = warehouseId.Value,
            Status = DocumentStatus.Pending,
            OrderDate = DateTime.UtcNow,
            TotalAmount = total,
            Lines = lines,
        };
        order.ApplyCreated(User);

        _dbContext.PurchaseOrders.Add(order);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(new { order.PublicId, order.OrderNumber }, "Purchase order created.", HttpContext.TraceIdentifier));
    }

    [HttpPost("{publicId:guid}/approve")]
    [HasPermission("Purchase.Approve")]
    public async Task<IActionResult> ApproveAsync(Guid publicId, CancellationToken cancellationToken)
    {
        PurchaseOrder? order = await _dbContext.PurchaseOrders.FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);
        if (order is null)
        {
            return NotFound(ApiResponse<object>.Fail("Purchase order not found.", HttpContext.TraceIdentifier));
        }

        if (order.Status != DocumentStatus.Pending)
        {
            return BadRequest(ApiResponse<object>.Fail("Only pending purchase orders can be approved.", HttpContext.TraceIdentifier));
        }

        order.Status = DocumentStatus.Approved;
        order.ApplyUpdated(User);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(null, "Purchase order approved.", HttpContext.TraceIdentifier));
    }

    [HttpPut("{publicId:guid}")]
    [HasPermission("Purchase.Edit")]
    public async Task<IActionResult> UpdateAsync(Guid publicId, [FromBody] PurchaseOrderCreateRequest request, CancellationToken cancellationToken)
    {
        PurchaseOrder? order = await _dbContext.PurchaseOrders.Include(x => x.Lines).FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);
        if (order is null)
        {
            return NotFound(ApiResponse<object>.Fail("Purchase order not found.", HttpContext.TraceIdentifier));
        }

        if (order.Status != DocumentStatus.Pending)
        {
            return BadRequest(ApiResponse<object>.Fail("Only pending purchase orders can be edited.", HttpContext.TraceIdentifier));
        }

        int? supplierId = await _dbContext.Suppliers.Where(x => x.PublicId == request.SupplierPublicId).Select(x => (int?)x.Id).FirstOrDefaultAsync(cancellationToken);
        int? warehouseId = await _dbContext.Warehouses.Where(x => x.PublicId == request.WarehousePublicId).Select(x => (int?)x.Id).FirstOrDefaultAsync(cancellationToken);
        if (supplierId is null || warehouseId is null)
        {
            return NotFound(ApiResponse<object>.Fail("Supplier or warehouse not found.", HttpContext.TraceIdentifier));
        }

        List<PurchaseOrderLine> lines = new();
        decimal total = 0;
        foreach (PurchaseOrderLineRequest line in request.Lines)
        {
            int? productId = await _dbContext.Products.Where(x => x.PublicId == line.ProductPublicId).Select(x => (int?)x.Id).FirstOrDefaultAsync(cancellationToken);
            if (productId is null)
            {
                return NotFound(ApiResponse<object>.Fail("Product not found.", HttpContext.TraceIdentifier));
            }

            lines.Add(new PurchaseOrderLine { ProductId = productId.Value, Quantity = line.Quantity, UnitPrice = line.UnitPrice });
            total += line.Quantity * line.UnitPrice;
        }

        _dbContext.PurchaseOrderLines.RemoveRange(order.Lines);
        order.Lines = lines;
        order.SupplierId = supplierId.Value;
        order.WarehouseId = warehouseId.Value;
        order.TotalAmount = total;
        order.ApplyUpdated(User);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(null, "Purchase order updated.", HttpContext.TraceIdentifier));
    }

    [HttpDelete("{publicId:guid}")]
    [HasPermission("Purchase.Delete")]
    public async Task<IActionResult> DeleteAsync(Guid publicId, CancellationToken cancellationToken)
    {
        PurchaseOrder? order = await _dbContext.PurchaseOrders.FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);
        if (order is null)
        {
            return NotFound(ApiResponse<object>.Fail("Purchase order not found.", HttpContext.TraceIdentifier));
        }

        if (order.Status != DocumentStatus.Pending)
        {
            return BadRequest(ApiResponse<object>.Fail("Only pending purchase orders can be deleted.", HttpContext.TraceIdentifier));
        }

        order.ApplyDeleted(User);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(null, "Purchase order deleted.", HttpContext.TraceIdentifier));
    }
}

public sealed class PurchaseOrderCreateRequest
{
    public Guid SupplierPublicId { get; set; }
    public Guid WarehousePublicId { get; set; }
    public List<PurchaseOrderLineRequest> Lines { get; set; } = new();
}

public sealed class PurchaseOrderLineRequest
{
    public Guid ProductPublicId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}
