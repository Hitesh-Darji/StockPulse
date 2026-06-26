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

/// <summary>
/// Role management endpoints.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/roles")]
public sealed class RolesController : ControllerBase
{
    private readonly WarehouseHubDbContext _dbContext;

    public RolesController(WarehouseHubDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    [HasPermission("Roles.View")]
    public async Task<IActionResult> GetAsync([FromQuery] PaginationRequest request, CancellationToken cancellationToken)
    {
        IQueryable<Role> query = _dbContext.Roles.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            query = query.Where(x => x.Name.Contains(request.Search));
        }

        int total = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderBy(x => x.Name)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(x => new
            {
                x.PublicId,
                x.Name,
                x.Description,
                x.IsEnabled,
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
            x.Description,
            x.IsEnabled,
            x.CreatedDate,
            CreatedBy = AuditUserResolver.ResolveName(names, x.CreatedByUserId),
            x.UpdatedDate,
            UpdatedBy = AuditUserResolver.ResolveName(names, x.UpdatedByUserId),
        }).ToList();

        return Ok(ApiResponse<PagedResult<object>>.Ok(new PagedResult<object>
        {
            Items = items,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalCount = total
        }, "Roles loaded.", HttpContext.TraceIdentifier));
    }

    [HttpPost]
    [HasPermission("Roles.Create")]
    public async Task<IActionResult> CreateAsync([FromBody] CreateRoleRequest request, CancellationToken cancellationToken)
    {
        Role role = new() { Name = request.Name, Description = request.Description };
        role.ApplyCreated(User);
        _dbContext.Roles.Add(role);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(new { role.PublicId }, "Role created.", HttpContext.TraceIdentifier));
    }

    [HttpPut("{publicId:guid}")]
    [HasPermission("Roles.Edit")]
    public async Task<IActionResult> UpdateAsync(Guid publicId, [FromBody] UpdateRoleRequest request, CancellationToken cancellationToken)
    {
        Role? role = await _dbContext.Roles.FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);
        if (role is null)
        {
            return NotFound(ApiResponse<object>.Fail("Role not found.", HttpContext.TraceIdentifier));
        }

        role.Name = request.Name;
        role.Description = request.Description;
        role.IsEnabled = request.IsEnabled;
        role.ApplyUpdated(User);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(null, "Role updated.", HttpContext.TraceIdentifier));
    }

    [HttpDelete("{publicId:guid}")]
    [HasPermission("Roles.Delete")]
    public async Task<IActionResult> DeleteAsync(Guid publicId, CancellationToken cancellationToken)
    {
        Role? role = await _dbContext.Roles.FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);
        if (role is null)
        {
            return NotFound(ApiResponse<object>.Fail("Role not found.", HttpContext.TraceIdentifier));
        }

        role.ApplyDeleted(User);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(null, "Role deleted.", HttpContext.TraceIdentifier));
    }

    [HttpPost("{publicId:guid}/clone")]
    [HasPermission("Roles.Create")]
    public async Task<IActionResult> CloneAsync(Guid publicId, [FromBody] CloneRoleRequest request, CancellationToken cancellationToken)
    {
        Role? source = await _dbContext.Roles.FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);
        if (source is null)
        {
            return NotFound(ApiResponse<object>.Fail("Source role not found.", HttpContext.TraceIdentifier));
        }

        Role role = new() { Name = request.Name, Description = request.Description };
        role.ApplyCreated(User);
        _dbContext.Roles.Add(role);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var sourcePermissions = await _dbContext.RolePermissions.Where(x => x.RoleId == source.Id).ToListAsync(cancellationToken);
        _dbContext.RolePermissions.AddRange(sourcePermissions.Select(x => new RolePermission { RoleId = role.Id, PermissionId = x.PermissionId }));
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(ApiResponse<object>.Ok(new { role.PublicId }, "Role cloned.", HttpContext.TraceIdentifier));
    }

    [HttpPost("{publicId:guid}/permissions")]
    [HasPermission("Roles.Edit")]
    public async Task<IActionResult> AssignPermissionAsync(Guid publicId, [FromBody] AssignPermissionRequest request, CancellationToken cancellationToken)
    {
        Role? role = await _dbContext.Roles.FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);
        Domain.Entities.Permission? permission = await _dbContext.Permissions.FirstOrDefaultAsync(x => x.PublicId == request.PermissionPublicId, cancellationToken);
        if (role is null || permission is null)
        {
            return NotFound(ApiResponse<object>.Fail("Role or permission not found.", HttpContext.TraceIdentifier));
        }

        bool exists = await _dbContext.RolePermissions.AnyAsync(x => x.RoleId == role.Id && x.PermissionId == permission.Id, cancellationToken);
        if (!exists)
        {
            _dbContext.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = permission.Id });
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return Ok(ApiResponse<object>.Ok(null, "Permission assigned.", HttpContext.TraceIdentifier));
    }

    [HttpGet("{publicId:guid}/permissions")]
    [HasPermission("Roles.View")]
    public async Task<IActionResult> GetPermissionsAsync(Guid publicId, CancellationToken cancellationToken)
    {
        Role? role = await _dbContext.Roles.AsNoTracking().FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);
        if (role is null)
        {
            return NotFound(ApiResponse<object>.Fail("Role not found.", HttpContext.TraceIdentifier));
        }

        var permissions = await _dbContext.RolePermissions
            .Where(x => x.RoleId == role.Id)
            .Join(_dbContext.Permissions.AsNoTracking(), rp => rp.PermissionId, p => p.Id, (_, p) => new { p.PublicId, p.Code, p.Module, p.Action })
            .OrderBy(x => x.Module)
            .ThenBy(x => x.Action)
            .ToListAsync(cancellationToken);

        return Ok(ApiResponse<object>.Ok(permissions, "Role permissions loaded.", HttpContext.TraceIdentifier));
    }

    [HttpPut("{publicId:guid}/permissions")]
    [HasPermission("Roles.Edit")]
    public async Task<IActionResult> SetPermissionsAsync(Guid publicId, [FromBody] SetRolePermissionsRequest request, CancellationToken cancellationToken)
    {
        Role? role = await _dbContext.Roles.FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);
        if (role is null)
        {
            return NotFound(ApiResponse<object>.Fail("Role not found.", HttpContext.TraceIdentifier));
        }

        var existing = await _dbContext.RolePermissions.Where(x => x.RoleId == role.Id).ToListAsync(cancellationToken);
        _dbContext.RolePermissions.RemoveRange(existing);

        if (request.PermissionPublicIds.Count > 0)
        {
            var permissionIds = await _dbContext.Permissions
                .Where(x => request.PermissionPublicIds.Contains(x.PublicId))
                .Select(x => x.Id)
                .ToListAsync(cancellationToken);
            _dbContext.RolePermissions.AddRange(permissionIds.Select(pid => new RolePermission { RoleId = role.Id, PermissionId = pid }));
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(null, "Role permissions updated.", HttpContext.TraceIdentifier));
    }
}

public class CreateRoleRequest
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

public sealed class UpdateRoleRequest : CreateRoleRequest
{
    public bool IsEnabled { get; set; } = true;
}

public sealed class CloneRoleRequest : CreateRoleRequest
{
}

public sealed class AssignPermissionRequest
{
    public Guid PermissionPublicId { get; set; }
}

public sealed class SetRolePermissionsRequest
{
    public List<Guid> PermissionPublicIds { get; set; } = new();
}
