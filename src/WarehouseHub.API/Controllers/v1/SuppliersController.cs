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
[Route("api/v{version:apiVersion}/suppliers")]
public sealed class SuppliersController : ControllerBase
{
    private readonly WarehouseHubDbContext _dbContext;
    public SuppliersController(WarehouseHubDbContext dbContext) => _dbContext = dbContext;

    [HttpGet]
    [HasPermission("Supplier.View")]
    public async Task<IActionResult> GetAsync([FromQuery] PaginationRequest request, CancellationToken cancellationToken)
    {
        IQueryable<Supplier> query = _dbContext.Suppliers.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            query = query.Where(x => x.Name.Contains(request.Search) || x.Code.Contains(request.Search) || x.ContactPerson.Contains(request.Search));
        }

        int total = await query.CountAsync(cancellationToken);
        var rows = await query.OrderBy(x => x.Name).Skip((request.PageNumber - 1) * request.PageSize).Take(request.PageSize)
            .Select(x => new
            {
                x.PublicId,
                x.Name,
                x.Code,
                x.ContactPerson,
                x.Phone,
                x.Email,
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
            x.ContactPerson,
            x.Phone,
            x.Email,
            x.IsActive,
            x.CreatedDate,
            CreatedBy = AuditUserResolver.ResolveName(names, x.CreatedByUserId),
            x.UpdatedDate,
            UpdatedBy = AuditUserResolver.ResolveName(names, x.UpdatedByUserId),
        }).ToList();

        return Ok(ApiResponse<PagedResult<object>>.Ok(new PagedResult<object> { Items = items, PageNumber = request.PageNumber, PageSize = request.PageSize, TotalCount = total }, "Suppliers loaded.", HttpContext.TraceIdentifier));
    }

    [HttpPost]
    [HasPermission("Supplier.Create")]
    public async Task<IActionResult> CreateAsync([FromBody] SupplierUpsertRequest request, CancellationToken cancellationToken)
    {
        Supplier entity = new()
        {
            Name = request.Name,
            Code = request.Code,
            ContactPerson = request.ContactPerson,
            Phone = request.Phone,
            Email = request.Email,
            IsActive = request.IsActive,
        };
        entity.ApplyCreated(User);
        _dbContext.Suppliers.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(new { entity.PublicId }, "Supplier created.", HttpContext.TraceIdentifier));
    }

    [HttpPut("{publicId:guid}")]
    [HasPermission("Supplier.Edit")]
    public async Task<IActionResult> UpdateAsync(Guid publicId, [FromBody] SupplierUpsertRequest request, CancellationToken cancellationToken)
    {
        Supplier? entity = await _dbContext.Suppliers.FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);
        if (entity is null) return NotFound(ApiResponse<object>.Fail("Supplier not found.", HttpContext.TraceIdentifier));
        entity.Name = request.Name;
        entity.Code = request.Code;
        entity.ContactPerson = request.ContactPerson;
        entity.Phone = request.Phone;
        entity.Email = request.Email;
        entity.IsActive = request.IsActive;
        entity.ApplyUpdated(User);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(null, "Supplier updated.", HttpContext.TraceIdentifier));
    }

    [HttpDelete("{publicId:guid}")]
    [HasPermission("Supplier.Delete")]
    public async Task<IActionResult> DeleteAsync(Guid publicId, CancellationToken cancellationToken)
    {
        Supplier? entity = await _dbContext.Suppliers.FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);
        if (entity is null) return NotFound(ApiResponse<object>.Fail("Supplier not found.", HttpContext.TraceIdentifier));
        entity.ApplyDeleted(User);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(null, "Supplier deleted.", HttpContext.TraceIdentifier));
    }
}

public sealed class SupplierUpsertRequest
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string ContactPerson { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}
