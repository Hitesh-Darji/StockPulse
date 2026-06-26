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
[Route("api/v{version:apiVersion}/categories")]
public sealed class CategoriesController : ControllerBase
{
    private readonly WarehouseHubDbContext _dbContext;
    public CategoriesController(WarehouseHubDbContext dbContext) => _dbContext = dbContext;

    [HttpGet]
    [HasPermission("Category.View")]
    public async Task<IActionResult> GetAsync([FromQuery] PaginationRequest request, CancellationToken cancellationToken)
    {
        IQueryable<Category> query = _dbContext.Categories.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            query = query.Where(x => x.Name.Contains(request.Search) || x.Code.Contains(request.Search));
        }

        int total = await query.CountAsync(cancellationToken);
        var rows = await query.OrderBy(x => x.Name)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(x => new
            {
                x.PublicId,
                x.Name,
                x.Code,
                x.Description,
                x.IsActive,
                x.CreatedDate,
                x.CreatedByUserId,
                x.UpdatedDate,
                x.UpdatedByUserId,
            })
            .ToListAsync(cancellationToken);

        var names = await _dbContext.ResolveNamesAsync(
            rows.SelectMany(x => new int?[] { x.CreatedByUserId, x.UpdatedByUserId }),
            cancellationToken);

        var items = rows.Select(x => new
        {
            x.PublicId,
            x.Name,
            x.Code,
            x.Description,
            x.IsActive,
            x.CreatedDate,
            CreatedBy = AuditUserResolver.ResolveName(names, x.CreatedByUserId),
            x.UpdatedDate,
            UpdatedBy = AuditUserResolver.ResolveName(names, x.UpdatedByUserId),
        }).ToList();

        return Ok(ApiResponse<PagedResult<object>>.Ok(new PagedResult<object> { Items = items, PageNumber = request.PageNumber, PageSize = request.PageSize, TotalCount = total }, "Categories loaded.", HttpContext.TraceIdentifier));
    }

    [HttpPost]
    [HasPermission("Category.Create")]
    public async Task<IActionResult> CreateAsync([FromBody] CategoryUpsertRequest request, CancellationToken cancellationToken)
    {
        Category entity = new() { Name = request.Name, Code = request.Code, Description = request.Description, IsActive = request.IsActive };
        entity.ApplyCreated(User);
        _dbContext.Categories.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(new { entity.PublicId }, "Category created.", HttpContext.TraceIdentifier));
    }

    [HttpPut("{publicId:guid}")]
    [HasPermission("Category.Edit")]
    public async Task<IActionResult> UpdateAsync(Guid publicId, [FromBody] CategoryUpsertRequest request, CancellationToken cancellationToken)
    {
        Category? entity = await _dbContext.Categories.FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);
        if (entity is null) return NotFound(ApiResponse<object>.Fail("Category not found.", HttpContext.TraceIdentifier));
        entity.Name = request.Name;
        entity.Code = request.Code;
        entity.Description = request.Description;
        entity.IsActive = request.IsActive;
        entity.ApplyUpdated(User);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(null, "Category updated.", HttpContext.TraceIdentifier));
    }

    [HttpDelete("{publicId:guid}")]
    [HasPermission("Category.Delete")]
    public async Task<IActionResult> DeleteAsync(Guid publicId, CancellationToken cancellationToken)
    {
        Category? entity = await _dbContext.Categories.FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);
        if (entity is null) return NotFound(ApiResponse<object>.Fail("Category not found.", HttpContext.TraceIdentifier));
        entity.ApplyDeleted(User);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(null, "Category deleted.", HttpContext.TraceIdentifier));
    }
}

public sealed class CategoryUpsertRequest
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}
