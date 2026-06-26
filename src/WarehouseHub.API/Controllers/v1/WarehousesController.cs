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
[Route("api/v{version:apiVersion}/warehouses")]
public sealed class WarehousesController : ControllerBase
{
    private readonly WarehouseHubDbContext _dbContext;
    public WarehousesController(WarehouseHubDbContext dbContext) => _dbContext = dbContext;

    [HttpGet]
    [HasPermission("Warehouse.View")]
    public async Task<IActionResult> GetAsync([FromQuery] PaginationRequest request, CancellationToken cancellationToken)
    {
        IQueryable<Warehouse> query = _dbContext.Warehouses.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            query = query.Where(x => x.Name.Contains(request.Search) || x.Code.Contains(request.Search));
        }

        int total = await query.CountAsync(cancellationToken);
        var rows = await query.OrderBy(x => x.Name).Skip((request.PageNumber - 1) * request.PageSize).Take(request.PageSize)
            .Select(x => new
            {
                x.PublicId,
                x.Name,
                x.Code,
                x.Location,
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
            x.Location,
            x.IsActive,
            x.CreatedDate,
            CreatedBy = AuditUserResolver.ResolveName(names, x.CreatedByUserId),
            x.UpdatedDate,
            UpdatedBy = AuditUserResolver.ResolveName(names, x.UpdatedByUserId),
        }).ToList();

        return Ok(ApiResponse<PagedResult<object>>.Ok(new PagedResult<object> { Items = items, PageNumber = request.PageNumber, PageSize = request.PageSize, TotalCount = total }, "Warehouses loaded.", HttpContext.TraceIdentifier));
    }

    [HttpGet("{publicId:guid}")]
    [HasPermission("Warehouse.View")]
    public async Task<IActionResult> GetByIdAsync(Guid publicId, CancellationToken cancellationToken)
    {
        var item = await _dbContext.Warehouses.AsNoTracking()
            .Where(x => x.PublicId == publicId)
            .Select(x => new { x.PublicId, x.Name, x.Code, x.Location, x.IsActive })
            .FirstOrDefaultAsync(cancellationToken);

        if (item is null)
        {
            return NotFound(ApiResponse<object>.Fail("Warehouse not found.", HttpContext.TraceIdentifier));
        }

        return Ok(ApiResponse<object>.Ok(item, "Warehouse loaded.", HttpContext.TraceIdentifier));
    }

    [HttpPost]
    [HasPermission("Warehouse.Create")]
    public async Task<IActionResult> CreateAsync([FromBody] WarehouseUpsertRequest request, CancellationToken cancellationToken)
    {
        Warehouse entity = new() { Name = request.Name, Code = request.Code, Location = request.Location, IsActive = request.IsActive };
        entity.ApplyCreated(User);
        _dbContext.Warehouses.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(new { entity.PublicId }, "Warehouse created.", HttpContext.TraceIdentifier));
    }

    [HttpPut("{publicId:guid}")]
    [HasPermission("Warehouse.Edit")]
    public async Task<IActionResult> UpdateAsync(Guid publicId, [FromBody] WarehouseUpsertRequest request, CancellationToken cancellationToken)
    {
        Warehouse? entity = await _dbContext.Warehouses.FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);
        if (entity is null) return NotFound(ApiResponse<object>.Fail("Warehouse not found.", HttpContext.TraceIdentifier));
        entity.Name = request.Name;
        entity.Code = request.Code;
        entity.Location = request.Location;
        entity.IsActive = request.IsActive;
        entity.ApplyUpdated(User);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(null, "Warehouse updated.", HttpContext.TraceIdentifier));
    }

    [HttpDelete("{publicId:guid}")]
    [HasPermission("Warehouse.Delete")]
    public async Task<IActionResult> DeleteAsync(Guid publicId, CancellationToken cancellationToken)
    {
        Warehouse? entity = await _dbContext.Warehouses.FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);
        if (entity is null) return NotFound(ApiResponse<object>.Fail("Warehouse not found.", HttpContext.TraceIdentifier));
        entity.ApplyDeleted(User);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(null, "Warehouse deleted.", HttpContext.TraceIdentifier));
    }
}

public sealed class WarehouseUpsertRequest
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}
