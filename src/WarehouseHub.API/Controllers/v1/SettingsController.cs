using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WarehouseHub.API.Extensions;
using WarehouseHub.Domain.Entities;
using WarehouseHub.Infrastructure.Persistence;
using WarehouseHub.Shared.Contracts;

namespace WarehouseHub.API.Controllers.v1;

/// <summary>
/// Application settings endpoints.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/settings")]
public sealed class SettingsController : ControllerBase
{
    private readonly WarehouseHubDbContext _dbContext;

    public SettingsController(WarehouseHubDbContext dbContext) => _dbContext = dbContext;

    [HttpGet]
    [HasPermission("Settings.View")]
    public async Task<IActionResult> GetAsync(CancellationToken cancellationToken)
    {
        var items = await _dbContext.AppSettings.AsNoTracking()
            .OrderBy(x => x.Category).ThenBy(x => x.Key)
            .Select(x => new { x.PublicId, x.Key, x.Value, x.Category, x.Description })
            .ToListAsync(cancellationToken);

        return Ok(ApiResponse<object>.Ok(items, "Settings loaded.", HttpContext.TraceIdentifier));
    }

    [HttpPut("{publicId:guid}")]
    [HasPermission("Settings.Edit")]
    public async Task<IActionResult> UpdateAsync(Guid publicId, [FromBody] UpdateSettingRequest request, CancellationToken cancellationToken)
    {
        AppSetting? setting = await _dbContext.AppSettings.FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);
        if (setting is null)
        {
            return NotFound(ApiResponse<object>.Fail("Setting not found.", HttpContext.TraceIdentifier));
        }

        string oldValue = setting.Value;
        setting.Value = request.Value;
        setting.ApplyUpdated(User);

        AuditLog auditLog = new()
        {
            UserName = User.GetUserName(),
            Module = "Settings",
            Action = "Update",
            OldValue = oldValue,
            NewValue = request.Value,
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
            Browser = Request.Headers.UserAgent.ToString(),
            CorrelationId = HttpContext.TraceIdentifier,
        };
        auditLog.ApplyCreated(User);
        _dbContext.AuditLogs.Add(auditLog);

        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(null, "Setting updated.", HttpContext.TraceIdentifier));
    }
}

public sealed class UpdateSettingRequest
{
    public required string Value { get; init; }
}
