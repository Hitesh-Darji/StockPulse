using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WarehouseHub.API.Extensions;
using WarehouseHub.Infrastructure.Persistence;
using WarehouseHub.Shared.Contracts;

namespace WarehouseHub.API.Controllers.v1;

/// <summary>
/// Cross-entity global search.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/search")]
public sealed class SearchController : ControllerBase
{
    private readonly WarehouseHubDbContext _dbContext;

    public SearchController(WarehouseHubDbContext dbContext) => _dbContext = dbContext;

    [HttpGet]
    [HasPermission("Dashboard.View")]
    public async Task<IActionResult> SearchAsync([FromQuery] string q, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(q))
        {
            return Ok(ApiResponse<object>.Ok(Array.Empty<object>(), "No query.", HttpContext.TraceIdentifier));
        }

        string term = q.Trim();

        var products = await _dbContext.Products.AsNoTracking()
            .Where(x => x.Name.Contains(term) || x.Sku.Contains(term))
            .Take(5)
            .Select(x => new { Type = "Product", x.PublicId, Label = x.Name, Detail = x.Sku })
            .ToListAsync(cancellationToken);

        var warehouses = await _dbContext.Warehouses.AsNoTracking()
            .Where(x => x.Name.Contains(term) || x.Code.Contains(term))
            .Take(5)
            .Select(x => new { Type = "Warehouse", x.PublicId, Label = x.Name, Detail = x.Code })
            .ToListAsync(cancellationToken);

        var users = await _dbContext.Users.AsNoTracking()
            .Where(x => x.UserName.Contains(term) || x.Email.Contains(term))
            .Take(5)
            .Select(x => new { Type = "User", x.PublicId, Label = x.UserName, Detail = x.Email })
            .ToListAsync(cancellationToken);

        var orders = await _dbContext.PurchaseOrders.AsNoTracking()
            .Where(x => x.OrderNumber.Contains(term))
            .Take(5)
            .Select(x => new { Type = "PurchaseOrder", x.PublicId, Label = x.OrderNumber, Detail = x.Status.ToString() })
            .ToListAsync(cancellationToken);

        var results = products.Cast<object>()
            .Concat(warehouses)
            .Concat(users)
            .Concat(orders)
            .ToList();

        return Ok(ApiResponse<object>.Ok(results, "Search completed.", HttpContext.TraceIdentifier));
    }
}
