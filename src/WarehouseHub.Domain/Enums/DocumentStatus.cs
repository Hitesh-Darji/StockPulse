namespace WarehouseHub.Domain.Enums;

/// <summary>
/// Common document workflow status.
/// </summary>
public enum DocumentStatus
{
    Draft = 0,
    Pending = 1,
    Approved = 2,
    Completed = 3,
    Cancelled = 4
}
