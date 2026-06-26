using Microsoft.EntityFrameworkCore;

namespace WarehouseHub.Infrastructure.Persistence;

/// <summary>
/// Resolves audit user ids to display names for API responses.
/// </summary>
public static class AuditUserResolver
{
    public static string FormatDisplayName(string firstName, string lastName, string userName)
    {
        string full = $"{firstName} {lastName}".Trim();
        return string.IsNullOrWhiteSpace(full) ? userName : full;
    }

    public static async Task<Dictionary<int, string>> ResolveNamesAsync(
        this WarehouseHubDbContext dbContext,
        IEnumerable<int?> userIds,
        CancellationToken cancellationToken = default)
    {
        List<int> ids = userIds.Where(x => x.HasValue).Select(x => x!.Value).Distinct().ToList();
        if (ids.Count == 0)
        {
            return new Dictionary<int, string>();
        }

        return await dbContext.Users
            .AsNoTracking()
            .Where(u => ids.Contains(u.Id))
            .Select(u => new { u.Id, u.UserName, u.FirstName, u.LastName })
            .ToDictionaryAsync(
                x => x.Id,
                x => FormatDisplayName(x.FirstName, x.LastName, x.UserName),
                cancellationToken);
    }

    public static string ResolveName(IReadOnlyDictionary<int, string> names, int? userId) =>
        userId.HasValue && names.TryGetValue(userId.Value, out string? name) ? name : "System";

    public static async Task<int> GetSeedSuperAdminIdAsync(
        this WarehouseHubDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        int? id = await dbContext.Users
            .AsNoTracking()
            .Where(u => u.UserName == "superadmin")
            .Select(u => (int?)u.Id)
            .FirstOrDefaultAsync(cancellationToken);

        return id ?? throw new InvalidOperationException("Seed user 'superadmin' was not found.");
    }
}
