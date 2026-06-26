using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WarehouseHub.API.Extensions;
using WarehouseHub.API.Models.v1;
using WarehouseHub.Domain.Entities;
using WarehouseHub.Infrastructure.Persistence;
using WarehouseHub.Infrastructure.Security;
using WarehouseHub.Shared.Contracts;

namespace WarehouseHub.API.Controllers.v1;

/// <summary>
/// User management endpoints.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/users")]
public sealed class UsersController : ControllerBase
{
    private readonly WarehouseHubDbContext _dbContext;
    private readonly AuthService _authService;

    public UsersController(WarehouseHubDbContext dbContext, AuthService authService)
    {
        _dbContext = dbContext;
        _authService = authService;
    }

    [HttpGet]
    [HasPermission("Users.View")]
    public async Task<IActionResult> GetAsync([FromQuery] PaginationRequest request, CancellationToken cancellationToken)
    {
        IQueryable<User> query = _dbContext.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            query = query.Where(x => x.UserName.Contains(request.Search) || x.Email.Contains(request.Search));
        }

        int total = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderBy(x => x.UserName)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(x => new
            {
                x.PublicId,
                x.UserName,
                x.Email,
                x.FirstName,
                x.LastName,
                x.IsActive,
                x.IsLocked,
                x.CreatedDate,
                x.CreatedByUserId,
                x.UpdatedDate,
                x.UpdatedByUserId,
                Roles = _dbContext.UserRoles
                    .Where(ur => ur.UserId == x.Id)
                    .Join(_dbContext.Roles, ur => ur.RoleId, r => r.Id, (_, r) => r.Name)
                    .ToList()
            })
            .ToListAsync(cancellationToken);

        var names = await _dbContext.ResolveNamesAsync(
            rows.SelectMany(x => new int?[] { x.CreatedByUserId, x.UpdatedByUserId }),
            cancellationToken);

        var items = rows.Select(x => new
        {
            x.PublicId,
            x.UserName,
            x.Email,
            x.FirstName,
            x.LastName,
            x.IsActive,
            x.IsLocked,
            x.CreatedDate,
            CreatedBy = AuditUserResolver.ResolveName(names, x.CreatedByUserId),
            x.UpdatedDate,
            UpdatedBy = AuditUserResolver.ResolveName(names, x.UpdatedByUserId),
            x.Roles,
        }).ToList();

        return Ok(ApiResponse<PagedResult<object>>.Ok(new PagedResult<object>
        {
            Items = items,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalCount = total
        }, "Users loaded.", HttpContext.TraceIdentifier));
    }

    [HttpPost]
    [HasPermission("Users.Create")]
    public async Task<IActionResult> CreateAsync([FromBody] CreateUserRequest request, CancellationToken cancellationToken)
    {
        User user = new()
        {
            UserName = request.UserName,
            Email = request.Email,
            FirstName = request.FirstName,
            LastName = request.LastName,
            Phone = request.Phone,
        };
        user.ApplyCreated(User);

        _dbContext.Users.Add(user);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await _authService.SetPasswordAsync(user, request.Password, cancellationToken);

        if (request.RolePublicIds.Count > 0)
        {
            var roleIds = await _dbContext.Roles
                .Where(x => request.RolePublicIds.Contains(x.PublicId))
                .Select(x => x.Id)
                .ToListAsync(cancellationToken);
            _dbContext.UserRoles.AddRange(roleIds.Select(roleId => new UserRole { UserId = user.Id, RoleId = roleId }));
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return Ok(ApiResponse<object>.Ok(new { user.PublicId }, "User created.", HttpContext.TraceIdentifier));
    }

    [HttpPut("{publicId:guid}")]
    [HasPermission("Users.Edit")]
    public async Task<IActionResult> UpdateAsync(Guid publicId, [FromBody] UpdateUserRequest request, CancellationToken cancellationToken)
    {
        User? user = await _dbContext.Users.FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);
        if (user is null)
        {
            return NotFound(ApiResponse<object>.Fail("User not found.", HttpContext.TraceIdentifier));
        }

        user.Email = request.Email;
        user.FirstName = request.FirstName;
        user.LastName = request.LastName;
        user.Phone = request.Phone;
        user.IsActive = request.IsActive;
        user.ApplyUpdated(User);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await SetUserRolesAsync(user.Id, request.RolePublicIds, cancellationToken);
        return Ok(ApiResponse<object>.Ok(null, "User updated.", HttpContext.TraceIdentifier));
    }

    [HttpDelete("{publicId:guid}")]
    [HasPermission("Users.Delete")]
    public async Task<IActionResult> DeleteAsync(Guid publicId, CancellationToken cancellationToken)
    {
        User? user = await _dbContext.Users.FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);
        if (user is null)
        {
            return NotFound(ApiResponse<object>.Fail("User not found.", HttpContext.TraceIdentifier));
        }

        user.ApplyDeleted(User);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(null, "User deleted.", HttpContext.TraceIdentifier));
    }

    [HttpGet("{publicId:guid}/roles")]
    [HasPermission("Users.View")]
    public async Task<IActionResult> GetRolesAsync(Guid publicId, CancellationToken cancellationToken)
    {
        User? user = await _dbContext.Users.AsNoTracking().FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);
        if (user is null)
        {
            return NotFound(ApiResponse<object>.Fail("User not found.", HttpContext.TraceIdentifier));
        }

        var roles = await _dbContext.UserRoles
            .Where(x => x.UserId == user.Id)
            .Join(_dbContext.Roles.AsNoTracking(), ur => ur.RoleId, r => r.Id, (_, r) => new { r.PublicId, r.Name })
            .ToListAsync(cancellationToken);

        return Ok(ApiResponse<object>.Ok(roles, "User roles loaded.", HttpContext.TraceIdentifier));
    }

    [HttpPost("{publicId:guid}/activate")]
    [HasPermission("Users.Edit")]
    public async Task<IActionResult> ActivateAsync(Guid publicId, CancellationToken cancellationToken) =>
        await SetActiveAsync(publicId, true, cancellationToken);

    [HttpPost("{publicId:guid}/deactivate")]
    [HasPermission("Users.Edit")]
    public async Task<IActionResult> DeactivateAsync(Guid publicId, CancellationToken cancellationToken) =>
        await SetActiveAsync(publicId, false, cancellationToken);

    [HttpPost("{publicId:guid}/lock")]
    [HasPermission("Users.Edit")]
    public async Task<IActionResult> LockAsync(Guid publicId, CancellationToken cancellationToken) =>
        await SetLockAsync(publicId, true, cancellationToken);

    [HttpPost("{publicId:guid}/unlock")]
    [HasPermission("Users.Edit")]
    public async Task<IActionResult> UnlockAsync(Guid publicId, CancellationToken cancellationToken) =>
        await SetLockAsync(publicId, false, cancellationToken);

    [HttpPost("{publicId:guid}/reset-password")]
    [HasPermission("Users.Edit")]
    public async Task<IActionResult> ResetPasswordAsync(Guid publicId, [FromBody] AdminResetPasswordRequest request, CancellationToken cancellationToken)
    {
        User? user = await _dbContext.Users.FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);
        if (user is null)
        {
            return NotFound(ApiResponse<object>.Fail("User not found.", HttpContext.TraceIdentifier));
        }

        try
        {
            await _authService.SetPasswordAsync(user, request.NewPassword, cancellationToken);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<object>.Fail(ex.Message, HttpContext.TraceIdentifier));
        }

        await _authService.LogoutAllAsync(user.Id, cancellationToken);
        return Ok(ApiResponse<object>.Ok(null, "Password reset completed.", HttpContext.TraceIdentifier));
    }

    [HttpGet("{publicId:guid}/login-history")]
    [HasPermission("Users.View")]
    public async Task<IActionResult> LoginHistoryAsync(Guid publicId, CancellationToken cancellationToken)
    {
        User? user = await _dbContext.Users.AsNoTracking().FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);
        if (user is null)
        {
            return NotFound(ApiResponse<object>.Fail("User not found.", HttpContext.TraceIdentifier));
        }

        var records = await _dbContext.LoginHistories.AsNoTracking()
            .Where(x => x.UserId == user.Id)
            .OrderByDescending(x => x.CreatedDate)
            .Take(50)
            .Select(x => new { x.CreatedDate, x.IsSuccess, x.IpAddress, x.Device, x.Browser })
            .ToListAsync(cancellationToken);

        return Ok(ApiResponse<object>.Ok(records, "Login history loaded.", HttpContext.TraceIdentifier));
    }

    private async Task<IActionResult> SetActiveAsync(Guid publicId, bool isActive, CancellationToken cancellationToken)
    {
        User? user = await _dbContext.Users.FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);
        if (user is null)
        {
            return NotFound(ApiResponse<object>.Fail("User not found.", HttpContext.TraceIdentifier));
        }

        user.IsActive = isActive;
        user.ApplyUpdated(User);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(null, $"User {(isActive ? "activated" : "deactivated")}.", HttpContext.TraceIdentifier));
    }

    private async Task<IActionResult> SetLockAsync(Guid publicId, bool isLocked, CancellationToken cancellationToken)
    {
        User? user = await _dbContext.Users.FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);
        if (user is null)
        {
            return NotFound(ApiResponse<object>.Fail("User not found.", HttpContext.TraceIdentifier));
        }

        user.IsLocked = isLocked;
        user.ApplyUpdated(User);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(null, $"User {(isLocked ? "locked" : "unlocked")}.", HttpContext.TraceIdentifier));
    }

    private async Task SetUserRolesAsync(int userId, IReadOnlyCollection<Guid> rolePublicIds, CancellationToken cancellationToken)
    {
        var existing = await _dbContext.UserRoles.Where(x => x.UserId == userId).ToListAsync(cancellationToken);
        _dbContext.UserRoles.RemoveRange(existing);

        if (rolePublicIds.Count > 0)
        {
            var roleIds = await _dbContext.Roles
                .Where(x => rolePublicIds.Contains(x.PublicId))
                .Select(x => x.Id)
                .ToListAsync(cancellationToken);
            _dbContext.UserRoles.AddRange(roleIds.Select(roleId => new UserRole { UserId = userId, RoleId = roleId }));
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}

public sealed class CreateUserRequest
{
    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public List<Guid> RolePublicIds { get; set; } = new();
}

public sealed class UpdateUserRequest
{
    public string Email { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public List<Guid> RolePublicIds { get; set; } = new();
}

public sealed class AdminResetPasswordRequest
{
    public string NewPassword { get; set; } = string.Empty;
}
