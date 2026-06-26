using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WarehouseHub.API.Extensions;
using WarehouseHub.Infrastructure.Persistence;
using WarehouseHub.Infrastructure.Security;
using WarehouseHub.Shared.Contracts;

namespace WarehouseHub.API.Controllers.v1;

/// <summary>
/// Current user profile endpoints.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/profile")]
public sealed class ProfileController : ControllerBase
{
    private readonly WarehouseHubDbContext _dbContext;
    private readonly AuthService _authService;

    public ProfileController(WarehouseHubDbContext dbContext, AuthService authService)
    {
        _dbContext = dbContext;
        _authService = authService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAsync(CancellationToken cancellationToken)
    {
        int? userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<object>.Fail("Invalid user context.", HttpContext.TraceIdentifier));
        }

        var profile = await _dbContext.Users.AsNoTracking()
            .Where(x => x.Id == userId)
            .Select(x => new
            {
                x.PublicId,
                x.UserName,
                x.Email,
                x.FirstName,
                x.LastName,
                x.Phone,
                x.IsActive,
                Roles = _dbContext.UserRoles
                    .Where(ur => ur.UserId == x.Id)
                    .Join(_dbContext.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => r.Name)
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (profile is null)
        {
            return NotFound(ApiResponse<object>.Fail("Profile not found.", HttpContext.TraceIdentifier));
        }

        return Ok(ApiResponse<object>.Ok(profile, "Profile loaded.", HttpContext.TraceIdentifier));
    }

    [HttpPut]
    public async Task<IActionResult> UpdateAsync([FromBody] UpdateProfileRequest request, CancellationToken cancellationToken)
    {
        int? userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<object>.Fail("Invalid user context.", HttpContext.TraceIdentifier));
        }

        Domain.Entities.User? user = await _dbContext.Users.FirstOrDefaultAsync(x => x.Id == userId, cancellationToken);
        if (user is null)
        {
            return NotFound(ApiResponse<object>.Fail("Profile not found.", HttpContext.TraceIdentifier));
        }

        user.FirstName = request.FirstName;
        user.LastName = request.LastName;
        user.Phone = request.Phone;
        user.Email = request.Email;
        user.ApplyUpdated(User);

        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(null, "Profile updated.", HttpContext.TraceIdentifier));
    }

    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePasswordAsync([FromBody] ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        int? userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<object>.Fail("Invalid user context.", HttpContext.TraceIdentifier));
        }

        Domain.Entities.User? user = await _dbContext.Users.FirstOrDefaultAsync(x => x.Id == userId, cancellationToken);
        if (user is null)
        {
            return NotFound(ApiResponse<object>.Fail("Profile not found.", HttpContext.TraceIdentifier));
        }

        (bool success, string message) = await _authService.ChangePasswordAsync(userId.Value, request.CurrentPassword, request.NewPassword, cancellationToken);
        if (!success)
        {
            return BadRequest(ApiResponse<object>.Fail(message, HttpContext.TraceIdentifier));
        }

        return Ok(ApiResponse<object>.Ok(null, message, HttpContext.TraceIdentifier));
    }
}

public sealed class UpdateProfileRequest
{
    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
    public string Phone { get; init; } = string.Empty;
    public required string Email { get; init; }
}

public sealed class ChangePasswordRequest
{
    public required string CurrentPassword { get; init; }
    public required string NewPassword { get; init; }
}
