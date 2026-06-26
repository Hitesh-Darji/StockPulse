using System.Security.Claims;
using WarehouseHub.Domain.Common;

namespace WarehouseHub.API.Extensions;

/// <summary>
/// Applies audit user ids from the current HTTP user.
/// </summary>
public static class EntityAuditExtensions
{
    public static void ApplyCreated(this BaseEntity entity, ClaimsPrincipal user) =>
        entity.CreatedByUserId = user.GetUserId();

    public static void ApplyUpdated(this BaseEntity entity, ClaimsPrincipal user)
    {
        entity.UpdatedByUserId = user.GetUserId();
        entity.UpdatedDate = DateTime.UtcNow;
    }

    public static void ApplyDeleted(this BaseEntity entity, ClaimsPrincipal user)
    {
        entity.DeletedByUserId = user.GetUserId();
        entity.DeletedDate = DateTime.UtcNow;
        entity.IsDeleted = true;
    }
}
