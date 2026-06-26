using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WarehouseHub.API.Extensions;
using WarehouseHub.API.Models.v1;
using WarehouseHub.Domain.Entities;
using WarehouseHub.Infrastructure.Persistence;
using WarehouseHub.Shared.Contracts;

namespace WarehouseHub.API.Controllers.v1;

[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/products")]
public sealed class ProductsController : ControllerBase
{
    private readonly WarehouseHubDbContext _dbContext;
    public ProductsController(WarehouseHubDbContext dbContext) => _dbContext = dbContext;

    [HttpGet]
    [HasPermission("Product.View")]
    public async Task<IActionResult> GetAsync([FromQuery] PaginationRequest request, CancellationToken cancellationToken)
    {
        IQueryable<Product> query = _dbContext.Products.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            query = query.Where(x => x.Name.Contains(request.Search) || x.Sku.Contains(request.Search));
        }

        int total = await query.CountAsync(cancellationToken);
        var rows = await (from p in query
                          join c in _dbContext.Categories on p.CategoryId equals c.Id
                          join s in _dbContext.Suppliers on p.SupplierId equals s.Id
                          orderby p.Name
                          select new
                          {
                              p.PublicId,
                              p.Name,
                              p.Sku,
                              CategoryName = c.Name,
                              SupplierName = s.Name,
                              p.UnitPrice,
                              p.ReorderLevel,
                              p.IsActive,
                              p.CreatedDate,
                              p.CreatedByUserId,
                              p.UpdatedDate,
                              p.UpdatedByUserId,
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
            x.Name,
            x.Sku,
            x.CategoryName,
            x.SupplierName,
            x.UnitPrice,
            x.ReorderLevel,
            x.IsActive,
            x.CreatedDate,
            CreatedBy = AuditUserResolver.ResolveName(names, x.CreatedByUserId),
            x.UpdatedDate,
            UpdatedBy = AuditUserResolver.ResolveName(names, x.UpdatedByUserId),
        }).ToList();

        return Ok(ApiResponse<PagedResult<object>>.Ok(new PagedResult<object> { Items = items, PageNumber = request.PageNumber, PageSize = request.PageSize, TotalCount = total }, "Products loaded.", HttpContext.TraceIdentifier));
    }

    [HttpPost]
    [HasPermission("Product.Create")]
    public async Task<IActionResult> CreateAsync([FromBody] ProductCreateRequest request, CancellationToken cancellationToken)
    {
        int? categoryId = await _dbContext.Categories.Where(x => x.PublicId == request.CategoryPublicId).Select(x => (int?)x.Id).FirstOrDefaultAsync(cancellationToken);
        int? supplierId = await _dbContext.Suppliers.Where(x => x.PublicId == request.SupplierPublicId).Select(x => (int?)x.Id).FirstOrDefaultAsync(cancellationToken);
        if (categoryId is null || supplierId is null)
        {
            return NotFound(ApiResponse<object>.Fail("Category or supplier not found.", HttpContext.TraceIdentifier));
        }

        Product entity = new()
        {
            Name = request.Name,
            Sku = request.Sku,
            CategoryId = categoryId.Value,
            SupplierId = supplierId.Value,
            UnitPrice = request.UnitPrice,
            ReorderLevel = request.ReorderLevel,
            ImageUrl = request.ImageUrl,
            IsActive = request.IsActive,
        };
        entity.ApplyCreated(User);

        _dbContext.Products.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(new { entity.PublicId }, "Product created.", HttpContext.TraceIdentifier));
    }

    [HttpPut("{publicId:guid}")]
    [HasPermission("Product.Edit")]
    public async Task<IActionResult> UpdateAsync(Guid publicId, [FromBody] ProductCreateRequest request, CancellationToken cancellationToken)
    {
        Product? entity = await _dbContext.Products.FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);
        if (entity is null) return NotFound(ApiResponse<object>.Fail("Product not found.", HttpContext.TraceIdentifier));
        int? categoryId = await _dbContext.Categories.Where(x => x.PublicId == request.CategoryPublicId).Select(x => (int?)x.Id).FirstOrDefaultAsync(cancellationToken);
        int? supplierId = await _dbContext.Suppliers.Where(x => x.PublicId == request.SupplierPublicId).Select(x => (int?)x.Id).FirstOrDefaultAsync(cancellationToken);
        if (categoryId is null || supplierId is null) return NotFound(ApiResponse<object>.Fail("Category or supplier not found.", HttpContext.TraceIdentifier));
        entity.Name = request.Name;
        entity.Sku = request.Sku;
        entity.CategoryId = categoryId.Value;
        entity.SupplierId = supplierId.Value;
        entity.UnitPrice = request.UnitPrice;
        entity.ReorderLevel = request.ReorderLevel;
        entity.ImageUrl = request.ImageUrl;
        entity.IsActive = request.IsActive;
        entity.ApplyUpdated(User);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(null, "Product updated.", HttpContext.TraceIdentifier));
    }

    [HttpDelete("{publicId:guid}")]
    [HasPermission("Product.Delete")]
    public async Task<IActionResult> DeleteAsync(Guid publicId, CancellationToken cancellationToken)
    {
        Product? entity = await _dbContext.Products.FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);
        if (entity is null) return NotFound(ApiResponse<object>.Fail("Product not found.", HttpContext.TraceIdentifier));
        entity.ApplyDeleted(User);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(null, "Product deleted.", HttpContext.TraceIdentifier));
    }
}

public sealed class ProductCreateRequest
{
    public string Name { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public Guid CategoryPublicId { get; set; }
    public Guid SupplierPublicId { get; set; }
    public decimal UnitPrice { get; set; }
    public int ReorderLevel { get; set; }
    public string? ImageUrl { get; set; }
    public bool IsActive { get; set; } = true;
}
