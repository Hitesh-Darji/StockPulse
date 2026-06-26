using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WarehouseHub.API.Extensions;
using WarehouseHub.API.Models.v1;
using WarehouseHub.Infrastructure.Persistence;
using WarehouseHub.Shared.Contracts;

namespace WarehouseHub.API.Controllers.v1;

/// <summary>
/// Permission management endpoints.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/permissions")]
public sealed class PermissionsController : ControllerBase
{
    private readonly WarehouseHubDbContext _dbContext;

    public PermissionsController(WarehouseHubDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    [HasPermission("Permissions.View")]
    public async Task<IActionResult> GetAsync([FromQuery] PaginationRequest request, CancellationToken cancellationToken)
    {
        IQueryable<Domain.Entities.Permission> query = _dbContext.Permissions.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            query = query.Where(x =>
                x.Code.Contains(request.Search) ||
                x.Module.Contains(request.Search) ||
                x.Action.Contains(request.Search));
        }

        int total = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderBy(x => x.Module)
            .ThenBy(x => x.Action)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(x => new
            {
                x.PublicId,
                x.Module,
                x.Action,
                x.Code,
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
            x.Module,
            x.Action,
            x.Code,
            x.CreatedDate,
            CreatedBy = AuditUserResolver.ResolveName(names, x.CreatedByUserId),
            x.UpdatedDate,
            UpdatedBy = AuditUserResolver.ResolveName(names, x.UpdatedByUserId),
        }).ToList();

        PagedResult<object> data = new()
        {
            Items = items,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalCount = total
        };

        return Ok(ApiResponse<PagedResult<object>>.Ok(data, "Permissions loaded.", HttpContext.TraceIdentifier));
    }

    [HttpGet("{publicId:guid}")]
    [HasPermission("Permissions.View")]
    public async Task<IActionResult> GetByIdAsync(Guid publicId, CancellationToken cancellationToken)
    {
        var row = await _dbContext.Permissions.AsNoTracking()
            .Where(x => x.PublicId == publicId)
            .Select(x => new
            {
                x.PublicId,
                x.Module,
                x.Action,
                x.Code,
                x.CreatedDate,
                x.CreatedByUserId,
                x.UpdatedDate,
                x.UpdatedByUserId,
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (row is null)
        {
            return NotFound(ApiResponse<object>.Fail("Permission not found.", HttpContext.TraceIdentifier));
        }

        var names = await _dbContext.ResolveNamesAsync(
            new int?[] { row.CreatedByUserId, row.UpdatedByUserId },
            cancellationToken);

        var item = new
        {
            row.PublicId,
            row.Module,
            row.Action,
            row.Code,
            row.CreatedDate,
            CreatedBy = AuditUserResolver.ResolveName(names, row.CreatedByUserId),
            row.UpdatedDate,
            UpdatedBy = AuditUserResolver.ResolveName(names, row.UpdatedByUserId),
        };

        return Ok(ApiResponse<object>.Ok(item, "Permission loaded.", HttpContext.TraceIdentifier));
    }

    [HttpPost]
    [HasPermission("Permissions.Create")]
    public async Task<IActionResult> CreateAsync([FromBody] PermissionUpsertRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Module) || string.IsNullOrWhiteSpace(request.Action))
        {
            return BadRequest(ApiResponse<object>.Fail("Module and action are required.", HttpContext.TraceIdentifier));
        }

        string code = $"{request.Module}.{request.Action}";
        Domain.Entities.Permission entity = new()
        {
            Module = request.Module.Trim(),
            Action = request.Action.Trim(),
            Code = code,
        };
        entity.ApplyCreated(User);
        _dbContext.Permissions.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(new { entity.PublicId }, "Permission created.", HttpContext.TraceIdentifier));
    }

    [HttpPut("{publicId:guid}")]
    [HasPermission("Permissions.Edit")]
    public async Task<IActionResult> UpdateAsync(Guid publicId, [FromBody] PermissionUpsertRequest request, CancellationToken cancellationToken)
    {
        Domain.Entities.Permission? entity = await _dbContext.Permissions.FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);
        if (entity is null)
        {
            return NotFound(ApiResponse<object>.Fail("Permission not found.", HttpContext.TraceIdentifier));
        }

        if (string.IsNullOrWhiteSpace(request.Module) || string.IsNullOrWhiteSpace(request.Action))
        {
            return BadRequest(ApiResponse<object>.Fail("Module and action are required.", HttpContext.TraceIdentifier));
        }

        entity.Module = request.Module.Trim();
        entity.Action = request.Action.Trim();
        entity.Code = $"{entity.Module}.{entity.Action}";
        entity.ApplyUpdated(User);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(null, "Permission updated.", HttpContext.TraceIdentifier));
    }

    [HttpDelete("{publicId:guid}")]
    [HasPermission("Permissions.Delete")]
    public async Task<IActionResult> DeleteAsync(Guid publicId, CancellationToken cancellationToken)
    {
        Domain.Entities.Permission? entity = await _dbContext.Permissions.FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);
        if (entity is null)
        {
            return NotFound(ApiResponse<object>.Fail("Permission not found.", HttpContext.TraceIdentifier));
        }

        entity.ApplyDeleted(User);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(null, "Permission deleted.", HttpContext.TraceIdentifier));
    }
}

public sealed class PermissionUpsertRequest
{
    public string Module { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
}
