namespace WarehouseHub.Domain.Common;

/// <summary>
/// Base entity with soft-delete, audit and concurrency fields.
/// </summary>
public abstract class BaseEntity
{
    /// <summary>
    /// Gets or sets internal identity key.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets public identifier exposed via APIs.
    /// </summary>
    public Guid PublicId { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Gets or sets created UTC date.
    /// </summary>
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Gets or sets the user id who created this record.
    /// </summary>
    public int? CreatedByUserId { get; set; }

    /// <summary>
    /// Gets or sets updated UTC date.
    /// </summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>
    /// Gets or sets the user id who last updated this record.
    /// </summary>
    public int? UpdatedByUserId { get; set; }

    /// <summary>
    /// Gets or sets deleted UTC date.
    /// </summary>
    public DateTime? DeletedDate { get; set; }

    /// <summary>
    /// Gets or sets the user id who deleted this record.
    /// </summary>
    public int? DeletedByUserId { get; set; }

    /// <summary>
    /// Gets or sets soft-delete flag.
    /// </summary>
    public bool IsDeleted { get; set; }

    /// <summary>
    /// Gets or sets concurrency token.
    /// </summary>
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
