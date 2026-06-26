using Microsoft.EntityFrameworkCore;
using WarehouseHub.Domain.Entities;

namespace WarehouseHub.Infrastructure.Persistence;

/// <summary>
/// Main EF Core DbContext.
/// </summary>
public sealed class WarehouseHubDbContext : DbContext
{
    public WarehouseHubDbContext(DbContextOptions<WarehouseHubDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<LoginHistory> LoginHistories => Set<LoginHistory>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<PasswordHistory> PasswordHistories => Set<PasswordHistory>();
    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<Warehouse> Warehouses => Set<Warehouse>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
    public DbSet<InventoryTransaction> InventoryTransactions => Set<InventoryTransaction>();
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<PurchaseOrderLine> PurchaseOrderLines => Set<PurchaseOrderLine>();
    public DbSet<GoodsReceipt> GoodsReceipts => Set<GoodsReceipt>();
    public DbSet<GoodsReceiptLine> GoodsReceiptLines => Set<GoodsReceiptLine>();
    public DbSet<StockTransfer> StockTransfers => Set<StockTransfer>();
    public DbSet<StockTransferLine> StockTransferLines => Set<StockTransferLine>();
    public DbSet<StockAdjustment> StockAdjustments => Set<StockAdjustment>();
    public DbSet<StockAdjustmentLine> StockAdjustmentLines => Set<StockAdjustmentLine>();
    public DbSet<AppSetting> AppSettings => Set<AppSetting>();
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<UserRole>().HasKey(x => new { x.UserId, x.RoleId });
        modelBuilder.Entity<RolePermission>().HasKey(x => new { x.RoleId, x.PermissionId });

        modelBuilder.Entity<User>().HasIndex(x => x.UserName).IsUnique();
        modelBuilder.Entity<Role>().HasIndex(x => x.Name).IsUnique();
        modelBuilder.Entity<Permission>().HasIndex(x => x.Code).IsUnique();
        modelBuilder.Entity<Warehouse>().HasIndex(x => x.Code).IsUnique();
        modelBuilder.Entity<Category>().HasIndex(x => x.Code).IsUnique();
        modelBuilder.Entity<Supplier>().HasIndex(x => x.Code).IsUnique();
        modelBuilder.Entity<Product>().HasIndex(x => x.Sku).IsUnique();
        modelBuilder.Entity<InventoryItem>().HasIndex(x => new { x.WarehouseId, x.ProductId }).IsUnique();
        modelBuilder.Entity<InventoryTransaction>().HasIndex(x => x.CreatedDate);
        modelBuilder.Entity<InventoryTransaction>().HasIndex(x => new { x.WarehouseId, x.ProductId });
        modelBuilder.Entity<PurchaseOrder>().HasIndex(x => x.OrderNumber).IsUnique();
        modelBuilder.Entity<GoodsReceipt>().HasIndex(x => x.ReceiptNumber).IsUnique();
        modelBuilder.Entity<StockTransfer>().HasIndex(x => x.TransferNumber).IsUnique();
        modelBuilder.Entity<StockAdjustment>().HasIndex(x => x.AdjustmentNumber).IsUnique();
        modelBuilder.Entity<AppSetting>().HasIndex(x => x.Key).IsUnique();

        modelBuilder.Entity<PurchaseOrder>()
            .HasMany(x => x.Lines)
            .WithOne()
            .HasForeignKey(x => x.PurchaseOrderId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<GoodsReceipt>()
            .HasMany(x => x.Lines)
            .WithOne()
            .HasForeignKey(x => x.GoodsReceiptId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<StockTransfer>()
            .HasMany(x => x.Lines)
            .WithOne()
            .HasForeignKey(x => x.StockTransferId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<StockAdjustment>()
            .HasMany(x => x.Lines)
            .WithOne()
            .HasForeignKey(x => x.StockAdjustmentId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<User>().Property(x => x.RowVersion).IsRowVersion();
        modelBuilder.Entity<Role>().Property(x => x.RowVersion).IsRowVersion();
        modelBuilder.Entity<Permission>().Property(x => x.RowVersion).IsRowVersion();
        modelBuilder.Entity<LoginHistory>().Property(x => x.RowVersion).IsRowVersion();
        modelBuilder.Entity<RefreshToken>().Property(x => x.RowVersion).IsRowVersion();
        modelBuilder.Entity<PasswordHistory>().Property(x => x.RowVersion).IsRowVersion();
        modelBuilder.Entity<PasswordResetToken>().Property(x => x.RowVersion).IsRowVersion();
        modelBuilder.Entity<AuditLog>().Property(x => x.RowVersion).IsRowVersion();
        modelBuilder.Entity<Warehouse>().Property(x => x.RowVersion).IsRowVersion();
        modelBuilder.Entity<Category>().Property(x => x.RowVersion).IsRowVersion();
        modelBuilder.Entity<Supplier>().Property(x => x.RowVersion).IsRowVersion();
        modelBuilder.Entity<Product>().Property(x => x.RowVersion).IsRowVersion();
        modelBuilder.Entity<Product>().Property(x => x.UnitPrice).HasPrecision(18, 2);
        modelBuilder.Entity<PurchaseOrder>().Property(x => x.TotalAmount).HasPrecision(18, 2);
        modelBuilder.Entity<PurchaseOrderLine>().Property(x => x.UnitPrice).HasPrecision(18, 2);
        modelBuilder.Entity<InventoryItem>().Property(x => x.RowVersion).IsRowVersion();
        modelBuilder.Entity<InventoryTransaction>().Property(x => x.RowVersion).IsRowVersion();
        modelBuilder.Entity<PurchaseOrder>().Property(x => x.RowVersion).IsRowVersion();
        modelBuilder.Entity<GoodsReceipt>().Property(x => x.RowVersion).IsRowVersion();
        modelBuilder.Entity<StockTransfer>().Property(x => x.RowVersion).IsRowVersion();
        modelBuilder.Entity<StockAdjustment>().Property(x => x.RowVersion).IsRowVersion();
        modelBuilder.Entity<AppSetting>().Property(x => x.RowVersion).IsRowVersion();
        modelBuilder.Entity<Notification>().Property(x => x.RowVersion).IsRowVersion();

        modelBuilder.Entity<User>().HasQueryFilter(x => !x.IsDeleted);
        modelBuilder.Entity<Role>().HasQueryFilter(x => !x.IsDeleted);
        modelBuilder.Entity<Permission>().HasQueryFilter(x => !x.IsDeleted);
        modelBuilder.Entity<LoginHistory>().HasQueryFilter(x => !x.IsDeleted);
        modelBuilder.Entity<RefreshToken>().HasQueryFilter(x => !x.IsDeleted);
        modelBuilder.Entity<PasswordHistory>().HasQueryFilter(x => !x.IsDeleted);
        modelBuilder.Entity<PasswordResetToken>().HasQueryFilter(x => !x.IsDeleted);
        modelBuilder.Entity<AuditLog>().HasQueryFilter(x => !x.IsDeleted);
        modelBuilder.Entity<Warehouse>().HasQueryFilter(x => !x.IsDeleted);
        modelBuilder.Entity<Category>().HasQueryFilter(x => !x.IsDeleted);
        modelBuilder.Entity<Supplier>().HasQueryFilter(x => !x.IsDeleted);
        modelBuilder.Entity<Product>().HasQueryFilter(x => !x.IsDeleted);
        modelBuilder.Entity<InventoryItem>().HasQueryFilter(x => !x.IsDeleted);
        modelBuilder.Entity<InventoryTransaction>().HasQueryFilter(x => !x.IsDeleted);
        modelBuilder.Entity<PurchaseOrder>().HasQueryFilter(x => !x.IsDeleted);
        modelBuilder.Entity<GoodsReceipt>().HasQueryFilter(x => !x.IsDeleted);
        modelBuilder.Entity<StockTransfer>().HasQueryFilter(x => !x.IsDeleted);
        modelBuilder.Entity<StockAdjustment>().HasQueryFilter(x => !x.IsDeleted);
        modelBuilder.Entity<AppSetting>().HasQueryFilter(x => !x.IsDeleted);
        modelBuilder.Entity<Notification>().HasQueryFilter(x => !x.IsDeleted);
    }
}
