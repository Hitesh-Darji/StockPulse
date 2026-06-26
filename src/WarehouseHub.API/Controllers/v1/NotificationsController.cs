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
/// User notification endpoints.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/notifications")]
public sealed class NotificationsController : ControllerBase
{
    private readonly WarehouseHubDbContext _dbContext;

    public NotificationsController(WarehouseHubDbContext dbContext) => _dbContext = dbContext;

    [HttpGet]
    public async Task<IActionResult> GetAsync([FromQuery] PaginationRequest request, CancellationToken cancellationToken)
    {
        int? userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<object>.Fail("Invalid user context.", HttpContext.TraceIdentifier));
        }

        IQueryable<Domain.Entities.Notification> query = _dbContext.Notifications
            .AsNoTracking()
            .Where(x => x.UserId == userId.Value);

        int total = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderByDescending(x => x.CreatedDate)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(x => new
            {
                x.PublicId,
                x.Title,
                x.Message,
                x.Module,
                x.IsRead,
                x.CreatedDate,
                x.ReadDate,
                x.CreatedByUserId,
            })
            .ToListAsync(cancellationToken);

        var names = await _dbContext.ResolveNamesAsync(
            rows.Select(x => x.CreatedByUserId),
            cancellationToken);

        var items = rows.Select(x => new
        {
            x.PublicId,
            x.Title,
            x.Message,
            x.Module,
            x.IsRead,
            x.CreatedDate,
            x.ReadDate,
            CreatedBy = AuditUserResolver.ResolveName(names, x.CreatedByUserId),
        }).ToList();

        return Ok(ApiResponse<PagedResult<object>>.Ok(
            new PagedResult<object> { Items = items, PageNumber = request.PageNumber, PageSize = request.PageSize, TotalCount = total },
            "Notifications loaded.",
            HttpContext.TraceIdentifier));
    }

    [HttpGet("unread-count")]
    public async Task<IActionResult> UnreadCountAsync(CancellationToken cancellationToken)
    {
        int? userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<object>.Fail("Invalid user context.", HttpContext.TraceIdentifier));
        }

        int count = await _dbContext.Notifications.CountAsync(x => x.UserId == userId && !x.IsRead, cancellationToken);
        return Ok(ApiResponse<object>.Ok(new { Count = count }, "Unread count loaded.", HttpContext.TraceIdentifier));
    }

    [HttpPost("{publicId:guid}/read")]
    public async Task<IActionResult> MarkReadAsync(Guid publicId, CancellationToken cancellationToken)
    {
        int? userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<object>.Fail("Invalid user context.", HttpContext.TraceIdentifier));
        }

        Domain.Entities.Notification? notification = await _dbContext.Notifications
            .FirstOrDefaultAsync(x => x.PublicId == publicId && x.UserId == userId, cancellationToken);

        if (notification is null)
        {
            return NotFound(ApiResponse<object>.Fail("Notification not found.", HttpContext.TraceIdentifier));
        }

        notification.IsRead = true;
        notification.ReadDate = DateTime.UtcNow;
        notification.UpdatedDate = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(ApiResponse<object>.Ok(null, "Notification marked as read.", HttpContext.TraceIdentifier));
    }

    [HttpDelete("{publicId:guid}")]
    public async Task<IActionResult> DeleteAsync(Guid publicId, CancellationToken cancellationToken)
    {
        int? userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<object>.Fail("Invalid user context.", HttpContext.TraceIdentifier));
        }

        Domain.Entities.Notification? notification = await _dbContext.Notifications
            .FirstOrDefaultAsync(x => x.PublicId == publicId && x.UserId == userId, cancellationToken);

        if (notification is null)
        {
            return NotFound(ApiResponse<object>.Fail("Notification not found.", HttpContext.TraceIdentifier));
        }

        notification.ApplyDeleted(User);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(null, "Notification deleted.", HttpContext.TraceIdentifier));
    }
}
