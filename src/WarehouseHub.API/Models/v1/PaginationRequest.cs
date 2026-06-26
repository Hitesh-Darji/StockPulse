namespace WarehouseHub.API.Models.v1;

/// <summary>
/// Pagination and search request.
/// </summary>
public sealed class PaginationRequest
{
    public int PageNumber { get; init; } = 1;
    public int PageSize { get; init; } = 10;
    public string? Search { get; init; }
}
