using Microsoft.EntityFrameworkCore;
using WarehouseHub.Domain.Entities;
using WarehouseHub.Domain.Enums;

using WarehouseHub.Infrastructure.Security;

namespace WarehouseHub.Infrastructure.Persistence;

/// <summary>
/// Seeds initial application data.
/// </summary>
public static class DataSeeder
{
    /// <summary>
    /// Seeds roles, permissions and demo users.
    /// </summary>
    public static async Task SeedAsync(WarehouseHubDbContext dbContext, CancellationToken cancellationToken = default)
    {
        if (await dbContext.Users.AnyAsync(cancellationToken))
        {
            await SupplementDemoDataAsync(dbContext, cancellationToken);
            await SeedTimelineDataV3Async(dbContext, cancellationToken);
            return;
        }

        List<string> modules =
        [
            "Dashboard", "Warehouse", "Product", "Category", "Supplier", "Purchase", "GoodsReceipt",
            "Inventory", "Transfer", "Reports", "Users", "Roles", "Permissions", "Settings", "Audit"
        ];

        List<string> actions = ["View", "Create", "Edit", "Delete", "Approve", "Reject", "Import", "Export", "Print", "Archive"];

        User superAdmin = CreateUser("superadmin", "superadmin@warehousehub.local", "SuperAdmin@123", "Super", "Admin", "9876543210");
        User admin = CreateUser("admin", "admin@warehousehub.local", "Admin@123", "Ravi", "Sharma", "9876500001");
        User whManager = CreateUser("whmanager", "wh.manager@warehousehub.local", "Manager@123", "Priya", "Mehta", "9876500002");
        User invManager = CreateUser("inventory", "inventory@warehousehub.local", "Inventory@123", "Karan", "Desai", "9876500003");
        User purManager = CreateUser("purchase", "purchase@warehousehub.local", "Purchase@123", "Neha", "Joshi", "9876500004");
        User staff = CreateUser("staff1", "staff@warehousehub.local", "Staff@123", "Amit", "Verma", "9876500005");
        User viewer = CreateUser("viewer", "viewer@warehousehub.local", "Viewer@123", "Sneha", "Patel", "9876500006");

        List<User> users = [superAdmin, admin, whManager, invManager, purManager, staff, viewer];

        var passwordHasher = new PasswordHasherService();
        foreach (User u in users)
        {
            string plain = u.UserName switch
            {
                "superadmin" => "SuperAdmin@123",
                "admin" => "Admin@123",
                "whmanager" => "Manager@123",
                "inventory" => "Inventory@123",
                "purchase" => "Purchase@123",
                "staff1" => "Staff@123",
                "viewer" => "Viewer@123",
                _ => "ChangeMe@123"
            };
            u.PasswordHash = passwordHasher.HashPassword(plain);
            u.PasswordChangedAt = DateTime.UtcNow;
        }

        dbContext.Users.AddRange(users);
        await dbContext.SaveChangesAsync(cancellationToken);
        int seedUserId = superAdmin.Id;
        foreach (User u in users)
        {
            u.CreatedByUserId = seedUserId;
        }

        List<Permission> permissions = modules
            .SelectMany(module => actions.Select(action => new Permission
            {
                Module = module,
                Action = action,
                Code = $"{module}.{action}",
                CreatedByUserId = seedUserId
            }))
            .ToList();

        Role superAdminRole = new() { Name = "Super Admin", Description = "Full system access", CreatedByUserId = seedUserId };
        Role adminRole = new() { Name = "Admin", Description = "Administrative access except destructive permission changes", CreatedByUserId = seedUserId };
        Role warehouseManagerRole = new() { Name = "Warehouse Manager", Description = "Warehouse, inventory and transfer operations", CreatedByUserId = seedUserId };
        Role inventoryManagerRole = new() { Name = "Inventory Manager", Description = "Stock levels, adjustments and transfers", CreatedByUserId = seedUserId };
        Role purchaseManagerRole = new() { Name = "Purchase Manager", Description = "Purchase orders, goods receipt and suppliers", CreatedByUserId = seedUserId };
        Role staffRole = new() { Name = "Staff", Description = "Day-to-day warehouse staff with limited create access", CreatedByUserId = seedUserId };
        Role viewerRole = new() { Name = "Viewer", Description = "Read-only access across modules", CreatedByUserId = seedUserId };

        List<Role> roles = [superAdminRole, adminRole, warehouseManagerRole, inventoryManagerRole, purchaseManagerRole, staffRole, viewerRole];

        dbContext.Permissions.AddRange(permissions);
        dbContext.Roles.AddRange(roles);
        dbContext.Warehouses.AddRange(
            new Warehouse { Name = "Central Warehouse", Code = "WH-CEN", Location = "Ahmedabad, Gujarat", CreatedByUserId = seedUserId },
            new Warehouse { Name = "North Warehouse", Code = "WH-NTH", Location = "Delhi NCR", CreatedByUserId = seedUserId },
            new Warehouse { Name = "West Distribution Hub", Code = "WH-WST", Location = "Mumbai, Maharashtra", CreatedByUserId = seedUserId },
            new Warehouse { Name = "South Cold Storage", Code = "WH-STH", Location = "Bengaluru, Karnataka", CreatedByUserId = seedUserId },
            new Warehouse { Name = "East Fulfillment Center", Code = "WH-EST", Location = "Kolkata, West Bengal", CreatedByUserId = seedUserId },
            new Warehouse { Name = "Express Micro-Hub", Code = "WH-EXP", Location = "Pune, Maharashtra", CreatedByUserId = seedUserId });

        dbContext.Categories.AddRange(
            new Category { Name = "Electronics", Code = "CAT-ELC", Description = "Scanners, printers and devices", CreatedByUserId = seedUserId },
            new Category { Name = "Consumables", Code = "CAT-CON", Description = "Packing and office supplies", CreatedByUserId = seedUserId },
            new Category { Name = "Furniture", Code = "CAT-FUR", Description = "Racks, desks and storage units", CreatedByUserId = seedUserId },
            new Category { Name = "Safety Equipment", Code = "CAT-SAF", Description = "PPE and safety gear", CreatedByUserId = seedUserId });

        dbContext.Suppliers.AddRange(
            new Supplier { Name = "Global Supplies Pvt Ltd", Code = "SUP-GLB", ContactPerson = "Anil Patel", Phone = "9999999999", Email = "sales@globalsupplies.com", CreatedByUserId = seedUserId },
            new Supplier { Name = "Prime Traders", Code = "SUP-PRM", ContactPerson = "Mehul Shah", Phone = "8888888888", Email = "orders@primetraders.com", CreatedByUserId = seedUserId },
            new Supplier { Name = "TechGear India", Code = "SUP-TGI", ContactPerson = "Divya Rao", Phone = "7777777777", Email = "support@techgear.in", CreatedByUserId = seedUserId },
            new Supplier { Name = "SafeWork Solutions", Code = "SUP-SWS", ContactPerson = "Rohit Nair", Phone = "6666666666", Email = "info@safework.co.in", CreatedByUserId = seedUserId });

        await dbContext.SaveChangesAsync(cancellationToken);

        int electronicsId = await dbContext.Categories.Where(x => x.Code == "CAT-ELC").Select(x => x.Id).FirstAsync(cancellationToken);
        int consumablesId = await dbContext.Categories.Where(x => x.Code == "CAT-CON").Select(x => x.Id).FirstAsync(cancellationToken);
        int furnitureId = await dbContext.Categories.Where(x => x.Code == "CAT-FUR").Select(x => x.Id).FirstAsync(cancellationToken);
        int safetyId = await dbContext.Categories.Where(x => x.Code == "CAT-SAF").Select(x => x.Id).FirstAsync(cancellationToken);
        int globalSupplierId = await dbContext.Suppliers.Where(x => x.Code == "SUP-GLB").Select(x => x.Id).FirstAsync(cancellationToken);
        int primeSupplierId = await dbContext.Suppliers.Where(x => x.Code == "SUP-PRM").Select(x => x.Id).FirstAsync(cancellationToken);
        int techSupplierId = await dbContext.Suppliers.Where(x => x.Code == "SUP-TGI").Select(x => x.Id).FirstAsync(cancellationToken);
        int safeSupplierId = await dbContext.Suppliers.Where(x => x.Code == "SUP-SWS").Select(x => x.Id).FirstAsync(cancellationToken);

        dbContext.Products.AddRange(
            new Product { Name = "Zebra Barcode Scanner", Sku = "PRD-0001", CategoryId = electronicsId, SupplierId = techSupplierId, UnitPrice = 12500, ReorderLevel = 15, CreatedByUserId = seedUserId },
            new Product { Name = "Thermal Label Printer", Sku = "PRD-0002", CategoryId = electronicsId, SupplierId = techSupplierId, UnitPrice = 18900, ReorderLevel = 8, CreatedByUserId = seedUserId },
            new Product { Name = "Packing Tape (48mm)", Sku = "PRD-0003", CategoryId = consumablesId, SupplierId = primeSupplierId, UnitPrice = 95, ReorderLevel = 200, CreatedByUserId = seedUserId },
            new Product { Name = "Bubble Wrap Roll", Sku = "PRD-0004", CategoryId = consumablesId, SupplierId = primeSupplierId, UnitPrice = 450, ReorderLevel = 80, CreatedByUserId = seedUserId },
            new Product { Name = "Steel Storage Rack 5-Tier", Sku = "PRD-0005", CategoryId = furnitureId, SupplierId = globalSupplierId, UnitPrice = 8500, ReorderLevel = 10, CreatedByUserId = seedUserId },
            new Product { Name = "Safety Helmet (ISI)", Sku = "PRD-0006", CategoryId = safetyId, SupplierId = safeSupplierId, UnitPrice = 320, ReorderLevel = 50, CreatedByUserId = seedUserId },
            new Product { Name = "High-Vis Safety Vest", Sku = "PRD-0007", CategoryId = safetyId, SupplierId = safeSupplierId, UnitPrice = 180, ReorderLevel = 100, CreatedByUserId = seedUserId },
            new Product { Name = "Handheld Pallet Jack", Sku = "PRD-0008", CategoryId = furnitureId, SupplierId = globalSupplierId, UnitPrice = 14500, ReorderLevel = 5, CreatedByUserId = seedUserId },
            new Product { Name = "Stretch Wrap Film (500m)", Sku = "PRD-0009", CategoryId = consumablesId, SupplierId = primeSupplierId, UnitPrice = 680, ReorderLevel = 60, CreatedByUserId = seedUserId },
            new Product { Name = "RFID Asset Tag Pack", Sku = "PRD-0010", CategoryId = electronicsId, SupplierId = techSupplierId, UnitPrice = 2400, ReorderLevel = 40, CreatedByUserId = seedUserId },
            new Product { Name = "Fire Extinguisher 6kg", Sku = "PRD-0011", CategoryId = safetyId, SupplierId = safeSupplierId, UnitPrice = 2200, ReorderLevel = 12, CreatedByUserId = seedUserId },
            new Product { Name = "Modular Workbench", Sku = "PRD-0012", CategoryId = furnitureId, SupplierId = globalSupplierId, UnitPrice = 11200, ReorderLevel = 8, CreatedByUserId = seedUserId });

        await dbContext.SaveChangesAsync(cancellationToken);

        int centralWhId = await dbContext.Warehouses.Where(x => x.Code == "WH-CEN").Select(x => x.Id).FirstAsync(cancellationToken);
        int northWhId = await dbContext.Warehouses.Where(x => x.Code == "WH-NTH").Select(x => x.Id).FirstAsync(cancellationToken);
        int westWhId = await dbContext.Warehouses.Where(x => x.Code == "WH-WST").Select(x => x.Id).FirstAsync(cancellationToken);
        int southWhId = await dbContext.Warehouses.Where(x => x.Code == "WH-STH").Select(x => x.Id).FirstAsync(cancellationToken);
        int eastWhId = await dbContext.Warehouses.Where(x => x.Code == "WH-EST").Select(x => x.Id).FirstAsync(cancellationToken);
        int expressWhId = await dbContext.Warehouses.Where(x => x.Code == "WH-EXP").Select(x => x.Id).FirstAsync(cancellationToken);

        var productIds = await dbContext.Products.OrderBy(x => x.Sku).Select(x => new { x.Id, x.Sku }).ToListAsync(cancellationToken);

        // Low stock (qty <= reorder), normal, high stock (qty > 3x reorder) across warehouses
        dbContext.InventoryItems.AddRange(
            new InventoryItem { WarehouseId = centralWhId, ProductId = productIds[0].Id, QuantityOnHand = 52, CreatedByUserId = seedUserId },
            new InventoryItem { WarehouseId = centralWhId, ProductId = productIds[1].Id, QuantityOnHand = 13, CreatedByUserId = seedUserId },
            new InventoryItem { WarehouseId = centralWhId, ProductId = productIds[2].Id, QuantityOnHand = 850, CreatedByUserId = seedUserId },
            new InventoryItem { WarehouseId = centralWhId, ProductId = productIds[3].Id, QuantityOnHand = 120, CreatedByUserId = seedUserId },
            new InventoryItem { WarehouseId = centralWhId, ProductId = productIds[8].Id, QuantityOnHand = 720, CreatedByUserId = seedUserId },
            new InventoryItem { WarehouseId = northWhId, ProductId = productIds[2].Id, QuantityOnHand = 95, CreatedByUserId = seedUserId },
            new InventoryItem { WarehouseId = northWhId, ProductId = productIds[5].Id, QuantityOnHand = 50, CreatedByUserId = seedUserId },
            new InventoryItem { WarehouseId = northWhId, ProductId = productIds[9].Id, QuantityOnHand = 28, CreatedByUserId = seedUserId },
            new InventoryItem { WarehouseId = westWhId, ProductId = productIds[4].Id, QuantityOnHand = 22, CreatedByUserId = seedUserId },
            new InventoryItem { WarehouseId = westWhId, ProductId = productIds[6].Id, QuantityOnHand = 106, CreatedByUserId = seedUserId },
            new InventoryItem { WarehouseId = westWhId, ProductId = productIds[1].Id, QuantityOnHand = 5, CreatedByUserId = seedUserId },
            new InventoryItem { WarehouseId = westWhId, ProductId = productIds[10].Id, QuantityOnHand = 4, CreatedByUserId = seedUserId },
            new InventoryItem { WarehouseId = southWhId, ProductId = productIds[7].Id, QuantityOnHand = 6, CreatedByUserId = seedUserId },
            new InventoryItem { WarehouseId = southWhId, ProductId = productIds[11].Id, QuantityOnHand = 3, CreatedByUserId = seedUserId },
            new InventoryItem { WarehouseId = eastWhId, ProductId = productIds[0].Id, QuantityOnHand = 55, CreatedByUserId = seedUserId },
            new InventoryItem { WarehouseId = eastWhId, ProductId = productIds[9].Id, QuantityOnHand = 180, CreatedByUserId = seedUserId },
            new InventoryItem { WarehouseId = expressWhId, ProductId = productIds[2].Id, QuantityOnHand = 45, CreatedByUserId = seedUserId },
            new InventoryItem { WarehouseId = expressWhId, ProductId = productIds[6].Id, QuantityOnHand = 250, CreatedByUserId = seedUserId });

        dbContext.PurchaseOrders.AddRange(
            new PurchaseOrder
            {
                OrderNumber = "PO-2025-0001",
                SupplierId = techSupplierId,
                WarehouseId = centralWhId,
                Status = DocumentStatus.Approved,
                OrderDate = DateTime.UtcNow.AddDays(-5),
                TotalAmount = 125000,
                CreatedByUserId = seedUserId,
                Lines = [new PurchaseOrderLine { ProductId = productIds[0].Id, Quantity = 10, UnitPrice = 12500 }]
            },
            new PurchaseOrder
            {
                OrderNumber = "PO-2025-0002",
                SupplierId = primeSupplierId,
                WarehouseId = northWhId,
                Status = DocumentStatus.Pending,
                OrderDate = DateTime.UtcNow.AddDays(-2),
                TotalAmount = 47500,
                CreatedByUserId = seedUserId,
                Lines =
                [
                    new PurchaseOrderLine { ProductId = productIds[2].Id, Quantity = 500, UnitPrice = 95 }
                ]
            },
            new PurchaseOrder
            {
                OrderNumber = "PO-2025-0003",
                SupplierId = safeSupplierId,
                WarehouseId = westWhId,
                Status = DocumentStatus.Pending,
                OrderDate = DateTime.UtcNow.AddDays(-1),
                TotalAmount = 18000,
                CreatedByUserId = seedUserId,
                Lines = [new PurchaseOrderLine { ProductId = productIds[6].Id, Quantity = 100, UnitPrice = 180 }]
            });

        dbContext.StockTransfers.AddRange(
            new StockTransfer
            {
                TransferNumber = "TRF-2025-0001",
                FromWarehouseId = centralWhId,
                ToWarehouseId = northWhId,
                Status = DocumentStatus.Pending,
                RequestDate = DateTime.UtcNow.AddDays(-1),
                CreatedByUserId = seedUserId,
                Lines = [new StockTransferLine { ProductId = productIds[2].Id, Quantity = 100 }]
            },
            new StockTransfer
            {
                TransferNumber = "TRF-2025-0002",
                FromWarehouseId = centralWhId,
                ToWarehouseId = westWhId,
                Status = DocumentStatus.Completed,
                RequestDate = DateTime.UtcNow.AddDays(-3),
                CreatedByUserId = seedUserId,
                Lines = [new StockTransferLine { ProductId = productIds[1].Id, Quantity = 5 }]
            },
            new StockTransfer
            {
                TransferNumber = "TRF-2025-0003",
                FromWarehouseId = eastWhId,
                ToWarehouseId = expressWhId,
                Status = DocumentStatus.Approved,
                RequestDate = DateTime.UtcNow.AddHours(-6),
                CreatedByUserId = seedUserId,
                Lines = [new StockTransferLine { ProductId = productIds[2].Id, Quantity = 50 }]
            });

        dbContext.StockAdjustments.AddRange(
            new StockAdjustment
            {
                AdjustmentNumber = "ADJ-2025-0001",
                WarehouseId = centralWhId,
                Reason = "Cycle count variance – tape rolls",
                Status = DocumentStatus.Pending,
                AdjustmentDate = DateTime.UtcNow,
                CreatedByUserId = seedUserId,
                Lines = [new StockAdjustmentLine { ProductId = productIds[2].Id, QuantityChange = -12 }]
            },
            new StockAdjustment
            {
                AdjustmentNumber = "ADJ-2025-0002",
                WarehouseId = westWhId,
                Reason = "Damaged safety vests write-off",
                Status = DocumentStatus.Completed,
                AdjustmentDate = DateTime.UtcNow.AddDays(-2),
                CreatedByUserId = seedUserId,
                Lines = [new StockAdjustmentLine { ProductId = productIds[6].Id, QuantityChange = -2 }]
            },
            new StockAdjustment
            {
                AdjustmentNumber = "ADJ-2025-0003",
                WarehouseId = northWhId,
                Reason = "Found stock during audit (+15 helmets)",
                Status = DocumentStatus.Completed,
                AdjustmentDate = DateTime.UtcNow.AddDays(-1),
                CreatedByUserId = seedUserId,
                Lines = [new StockAdjustmentLine { ProductId = productIds[5].Id, QuantityChange = 15 }]
            });

        dbContext.GoodsReceipts.AddRange(
            new GoodsReceipt
            {
                ReceiptNumber = "GRN-2025-0001",
                WarehouseId = centralWhId,
                Status = DocumentStatus.Completed,
                ReceivedDate = DateTime.UtcNow.AddDays(-4),
                CreatedByUserId = seedUserId,
                Lines = [new GoodsReceiptLine { ProductId = productIds[0].Id, Quantity = 10 }]
            },
            new GoodsReceipt
            {
                ReceiptNumber = "GRN-2025-0002",
                WarehouseId = northWhId,
                Status = DocumentStatus.Pending,
                ReceivedDate = DateTime.UtcNow,
                CreatedByUserId = seedUserId,
                Lines =
                [
                    new GoodsReceiptLine { ProductId = productIds[2].Id, Quantity = 200 },
                    new GoodsReceiptLine { ProductId = productIds[8].Id, Quantity = 50 }
                ]
            },
            new GoodsReceipt
            {
                ReceiptNumber = "GRN-2025-0003",
                WarehouseId = westWhId,
                Status = DocumentStatus.Completed,
                ReceivedDate = DateTime.UtcNow.AddDays(-2),
                CreatedByUserId = seedUserId,
                Lines = [new GoodsReceiptLine { ProductId = productIds[6].Id, Quantity = 100 }]
            });

        await dbContext.SaveChangesAsync(cancellationToken);

        DateTime now = DateTime.UtcNow;
        dbContext.InventoryTransactions.AddRange(
            Txn(seedUserId, centralWhId, productIds[0].Id, 42, 42, InventoryTransactionType.OpeningStock, "Inventory", "OPEN-CEN-SCANNER", "Opening stock", now.AddDays(-30)),
            Txn(seedUserId, centralWhId, productIds[2].Id, 850, 850, InventoryTransactionType.OpeningStock, "Inventory", "OPEN-CEN-TAPE", "High stock — bulk receipt", now.AddDays(-28)),
            Txn(seedUserId, westWhId, productIds[6].Id, 8, 8, InventoryTransactionType.OpeningStock, "Inventory", "OPEN-WST-VEST", "Low stock baseline", now.AddDays(-25)),
            Txn(seedUserId, centralWhId, productIds[0].Id, 10, 52, InventoryTransactionType.GoodsReceipt, "GoodsReceipt", "GRN-2025-0001", "PO delivery received", now.AddDays(-4)),
            Txn(seedUserId, westWhId, productIds[6].Id, 100, 108, InventoryTransactionType.GoodsReceipt, "GoodsReceipt", "GRN-2025-0003", "Safety vest inbound", now.AddDays(-2)),
            Txn(seedUserId, westWhId, productIds[6].Id, -2, 106, InventoryTransactionType.Adjustment, "StockAdjustment", "ADJ-2025-0002", "Damaged write-off", now.AddDays(-2)),
            Txn(seedUserId, northWhId, productIds[5].Id, 15, 50, InventoryTransactionType.Adjustment, "StockAdjustment", "ADJ-2025-0003", "Audit found stock", now.AddDays(-1)),
            Txn(seedUserId, centralWhId, productIds[1].Id, -5, 13, InventoryTransactionType.TransferOut, "StockTransfer", "TRF-2025-0002", "Transfer to West", now.AddDays(-3)),
            Txn(seedUserId, westWhId, productIds[1].Id, 5, 5, InventoryTransactionType.TransferIn, "StockTransfer", "TRF-2025-0002", "Transfer from Central", now.AddDays(-3)),
            Txn(seedUserId, centralWhId, productIds[2].Id, -12, 838, InventoryTransactionType.Adjustment, "StockAdjustment", "ADJ-2025-0001", "Cycle count variance", now));

        dbContext.UserRoles.AddRange(
            new UserRole { UserId = superAdmin.Id, RoleId = superAdminRole.Id },
            new UserRole { UserId = admin.Id, RoleId = adminRole.Id },
            new UserRole { UserId = whManager.Id, RoleId = warehouseManagerRole.Id },
            new UserRole { UserId = invManager.Id, RoleId = inventoryManagerRole.Id },
            new UserRole { UserId = purManager.Id, RoleId = purchaseManagerRole.Id },
            new UserRole { UserId = staff.Id, RoleId = staffRole.Id },
            new UserRole { UserId = viewer.Id, RoleId = viewerRole.Id });

        AssignPermissions(dbContext, superAdminRole.Id, permissions.Select(x => x.Id));
        AssignPermissions(dbContext, adminRole.Id, permissions.Where(x => !x.Code.StartsWith("Permissions.Delete") && !x.Code.StartsWith("Roles.Delete")).Select(x => x.Id));
        AssignPermissions(dbContext, warehouseManagerRole.Id, permissions.Where(x =>
            x.Module is "Dashboard" or "Warehouse" or "Inventory" or "Transfer" or "Reports" or "Product" or "Category"
            && x.Action is "View" or "Create" or "Edit" or "Approve" or "Export").Select(x => x.Id));
        AssignPermissions(dbContext, inventoryManagerRole.Id, permissions.Where(x =>
            (x.Module is "Inventory" or "Transfer" or "Product" or "Category" or "Warehouse" or "Dashboard" or "Reports")
            && x.Action is "View" or "Create" or "Edit" or "Approve" or "Export").Select(x => x.Id));
        AssignPermissions(dbContext, purchaseManagerRole.Id, permissions.Where(x =>
            (x.Module is "Purchase" or "GoodsReceipt" or "Supplier" or "Product" or "Dashboard" or "Reports")
            && x.Action is "View" or "Create" or "Edit" or "Approve" or "Reject" or "Export").Select(x => x.Id));
        AssignPermissions(dbContext, staffRole.Id, permissions.Where(x =>
            x.Action is "View" or "Create" && x.Module is not "Users" and not "Roles" and not "Permissions" and not "Settings").Select(x => x.Id));
        AssignPermissions(dbContext, viewerRole.Id, permissions.Where(x => x.Action == "View").Select(x => x.Id));

        dbContext.AppSettings.AddRange(
            new AppSetting { Key = "CompanyName", Value = "StockPulse OMS", Category = "General", Description = "Organization name", CreatedByUserId = seedUserId },
            new AppSetting { Key = "DefaultCurrency", Value = "INR", Category = "General", Description = "Default currency code", CreatedByUserId = seedUserId },
            new AppSetting { Key = "LowStockAlertEnabled", Value = "true", Category = "Inventory", Description = "Enable low stock alerts", CreatedByUserId = seedUserId },
            new AppSetting { Key = "PasswordExpiryDays", Value = "90", Category = "Security", Description = "Password expiry in days", CreatedByUserId = seedUserId },
            new AppSetting { Key = "DefaultWarehouse", Value = "WH-CEN", Category = "Operations", Description = "Default warehouse code", CreatedByUserId = seedUserId },
            new AppSetting { Key = "FiscalYearStart", Value = "04-01", Category = "General", Description = "Fiscal year start (MM-DD)", CreatedByUserId = seedUserId },
            new AppSetting { Key = "SeedDataVersion", Value = "3", Category = "System", Description = "Demo seed data version", CreatedByUserId = seedUserId });

        dbContext.Notifications.AddRange(
            new Notification { UserId = superAdmin.Id, Title = "Low Stock Alert", Message = "High-Vis Safety Vest is below reorder level in West Distribution Hub.", Module = "Inventory", CreatedByUserId = seedUserId },
            new Notification { UserId = whManager.Id, Title = "Pending Transfer", Message = "Transfer TRF-2025-0001 is awaiting approval.", Module = "Transfer", CreatedByUserId = seedUserId },
            new Notification { UserId = purManager.Id, Title = "Pending Purchase", Message = "Purchase order PO-2025-0002 is pending approval.", Module = "Purchase", CreatedByUserId = seedUserId },
            new Notification { UserId = invManager.Id, Title = "Adjustment Required", Message = "Cycle count adjustment ADJ-2025-0001 needs review.", Module = "Inventory", CreatedByUserId = seedUserId },
            new Notification { UserId = admin.Id, Title = "New User Onboarded", Message = "Staff user staff1 was created with Staff role.", Module = "Users", IsRead = true, ReadDate = DateTime.UtcNow, CreatedByUserId = seedUserId });

        dbContext.AuditLogs.AddRange(
            new AuditLog { UserName = "superadmin", Module = "Users", Action = "Create", NewValue = "7 demo users seeded", IpAddress = "127.0.0.1", Browser = "Seed", CorrelationId = Guid.NewGuid().ToString("N"), CreatedByUserId = seedUserId },
            new AuditLog { UserName = "admin", Module = "Warehouse", Action = "Create", NewValue = "WH-WST", IpAddress = "192.168.1.10", Browser = "Chrome", CorrelationId = Guid.NewGuid().ToString("N"), CreatedByUserId = seedUserId },
            new AuditLog { UserName = "purchase", Module = "Purchase", Action = "Create", NewValue = "PO-2025-0002", IpAddress = "192.168.1.15", Browser = "Edge", CorrelationId = Guid.NewGuid().ToString("N"), CreatedByUserId = seedUserId },
            new AuditLog { UserName = "inventory", Module = "Inventory", Action = "Edit", OldValue = "850", NewValue = "838", IpAddress = "192.168.1.12", Browser = "Chrome", CorrelationId = Guid.NewGuid().ToString("N"), CreatedByUserId = seedUserId });

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static async Task SupplementDemoDataAsync(WarehouseHubDbContext dbContext, CancellationToken cancellationToken)
{
    int seedUserId = await dbContext.GetSeedSuperAdminIdAsync(cancellationToken);
    string? seedVersion = await dbContext.AppSettings.AsNoTracking()
        .Where(x => x.Key == "SeedDataVersion")
        .Select(x => x.Value)
        .FirstOrDefaultAsync(cancellationToken);

    if (seedVersion == "2")
    {
        return;
    }

    if (!await dbContext.Warehouses.AnyAsync(x => x.Code == "WH-EST", cancellationToken))
    {
        dbContext.Warehouses.Add(new Warehouse { Name = "East Fulfillment Center", Code = "WH-EST", Location = "Kolkata, West Bengal", CreatedByUserId = seedUserId });
    }

    if (!await dbContext.Warehouses.AnyAsync(x => x.Code == "WH-EXP", cancellationToken))
    {
        dbContext.Warehouses.Add(new Warehouse { Name = "Express Micro-Hub", Code = "WH-EXP", Location = "Pune, Maharashtra", CreatedByUserId = seedUserId });
    }

    if (!await dbContext.Categories.AnyAsync(x => x.Code == "CAT-SAF", cancellationToken))
    {
        dbContext.Categories.Add(new Category { Name = "Safety Equipment", Code = "CAT-SAF", Description = "PPE and safety gear", CreatedByUserId = seedUserId });
    }

    if (!await dbContext.Suppliers.AnyAsync(x => x.Code == "SUP-TGI", cancellationToken))
    {
        dbContext.Suppliers.Add(new Supplier { Name = "TechGear India", Code = "SUP-TGI", ContactPerson = "Divya Rao", Phone = "7777777777", Email = "support@techgear.in", CreatedByUserId = seedUserId });
    }

    if (!await dbContext.Suppliers.AnyAsync(x => x.Code == "SUP-SWS", cancellationToken))
    {
        dbContext.Suppliers.Add(new Supplier { Name = "SafeWork Solutions", Code = "SUP-SWS", ContactPerson = "Rohit Nair", Phone = "6666666666", Email = "info@safework.co.in", CreatedByUserId = seedUserId });
    }

    await dbContext.SaveChangesAsync(cancellationToken);

    int electronicsId = await dbContext.Categories.Where(x => x.Code == "CAT-ELC").Select(x => x.Id).FirstOrDefaultAsync(cancellationToken);
    int consumablesId = await dbContext.Categories.Where(x => x.Code == "CAT-CON").Select(x => x.Id).FirstOrDefaultAsync(cancellationToken);
    int furnitureId = await dbContext.Categories.Where(x => x.Code == "CAT-FUR").Select(x => x.Id).FirstOrDefaultAsync(cancellationToken);
    int safetyId = await dbContext.Categories.Where(x => x.Code == "CAT-SAF").Select(x => x.Id).FirstOrDefaultAsync(cancellationToken);
    int globalSupplierId = await dbContext.Suppliers.Where(x => x.Code == "SUP-GLB").Select(x => x.Id).FirstOrDefaultAsync(cancellationToken);
    int primeSupplierId = await dbContext.Suppliers.Where(x => x.Code == "SUP-PRM").Select(x => x.Id).FirstOrDefaultAsync(cancellationToken);
    int techSupplierId = await dbContext.Suppliers.Where(x => x.Code == "SUP-TGI").Select(x => x.Id).FirstOrDefaultAsync(cancellationToken);
    int safeSupplierId = await dbContext.Suppliers.Where(x => x.Code == "SUP-SWS").Select(x => x.Id).FirstOrDefaultAsync(cancellationToken);

    string[] extraSkus = ["PRD-0007", "PRD-0008", "PRD-0009", "PRD-0010", "PRD-0011", "PRD-0012"];
    foreach (string sku in extraSkus)
    {
        if (await dbContext.Products.AnyAsync(x => x.Sku == sku, cancellationToken))
        {
            continue;
        }

        Product product = sku switch
        {
            "PRD-0007" => new Product { Name = "High-Vis Safety Vest", Sku = sku, CategoryId = safetyId, SupplierId = safeSupplierId, UnitPrice = 180, ReorderLevel = 100, CreatedByUserId = seedUserId },
            "PRD-0008" => new Product { Name = "Handheld Pallet Jack", Sku = sku, CategoryId = furnitureId, SupplierId = globalSupplierId, UnitPrice = 14500, ReorderLevel = 5, CreatedByUserId = seedUserId },
            "PRD-0009" => new Product { Name = "Stretch Wrap Film (500m)", Sku = sku, CategoryId = consumablesId, SupplierId = primeSupplierId, UnitPrice = 680, ReorderLevel = 60, CreatedByUserId = seedUserId },
            "PRD-0010" => new Product { Name = "RFID Asset Tag Pack", Sku = sku, CategoryId = electronicsId, SupplierId = techSupplierId, UnitPrice = 2400, ReorderLevel = 40, CreatedByUserId = seedUserId },
            "PRD-0011" => new Product { Name = "Fire Extinguisher 6kg", Sku = sku, CategoryId = safetyId, SupplierId = safeSupplierId, UnitPrice = 2200, ReorderLevel = 12, CreatedByUserId = seedUserId },
            _ => new Product { Name = "Modular Workbench", Sku = sku, CategoryId = furnitureId, SupplierId = globalSupplierId, UnitPrice = 11200, ReorderLevel = 8, CreatedByUserId = seedUserId },
        };
        dbContext.Products.Add(product);
    }

    await dbContext.SaveChangesAsync(cancellationToken);

    int centralWhId = await dbContext.Warehouses.Where(x => x.Code == "WH-CEN").Select(x => x.Id).FirstOrDefaultAsync(cancellationToken);
    int northWhId = await dbContext.Warehouses.Where(x => x.Code == "WH-NTH").Select(x => x.Id).FirstOrDefaultAsync(cancellationToken);
    int westWhId = await dbContext.Warehouses.Where(x => x.Code == "WH-WST").Select(x => x.Id).FirstOrDefaultAsync(cancellationToken);
    int southWhId = await dbContext.Warehouses.Where(x => x.Code == "WH-STH").Select(x => x.Id).FirstOrDefaultAsync(cancellationToken);
    int eastWhId = await dbContext.Warehouses.Where(x => x.Code == "WH-EST").Select(x => x.Id).FirstOrDefaultAsync(cancellationToken);
    int expressWhId = await dbContext.Warehouses.Where(x => x.Code == "WH-EXP").Select(x => x.Id).FirstOrDefaultAsync(cancellationToken);

    var productIds = await dbContext.Products.OrderBy(x => x.Sku).Select(x => new { x.Id, x.Sku }).ToListAsync(cancellationToken);
    if (productIds.Count >= 6 && centralWhId > 0)
    {
        async Task EnsureInventory(int warehouseId, int productId, int qty)
        {
            bool exists = await dbContext.InventoryItems.AnyAsync(x => x.WarehouseId == warehouseId && x.ProductId == productId, cancellationToken);
            if (!exists)
            {
                dbContext.InventoryItems.Add(new InventoryItem { WarehouseId = warehouseId, ProductId = productId, QuantityOnHand = qty, CreatedByUserId = seedUserId });
            }
        }

        if (productIds.Count > 6) await EnsureInventory(westWhId, productIds[6].Id, 106);
        if (productIds.Count > 10) await EnsureInventory(westWhId, productIds[10].Id, 4);
        if (productIds.Count > 7) await EnsureInventory(southWhId, productIds[7].Id, 6);
        if (productIds.Count > 11) await EnsureInventory(southWhId, productIds[11].Id, 3);
        if (productIds.Count > 8 && expressWhId > 0) await EnsureInventory(expressWhId, productIds[2].Id, 45);
        if (productIds.Count > 6 && expressWhId > 0) await EnsureInventory(expressWhId, productIds[6].Id, 250);
    }

    if (!await dbContext.PurchaseOrders.AnyAsync(x => x.OrderNumber == "PO-2025-0003", cancellationToken) && westWhId > 0 && safeSupplierId > 0 && productIds.Count > 6)
    {
        dbContext.PurchaseOrders.Add(new PurchaseOrder
        {
            OrderNumber = "PO-2025-0003",
            SupplierId = safeSupplierId,
            WarehouseId = westWhId,
            Status = DocumentStatus.Pending,
            OrderDate = DateTime.UtcNow.AddDays(-1),
            TotalAmount = 18000,
            CreatedByUserId = seedUserId,
            Lines = [new PurchaseOrderLine { ProductId = productIds[6].Id, Quantity = 100, UnitPrice = 180 }]
        });
    }

    if (!await dbContext.StockTransfers.AnyAsync(x => x.TransferNumber == "TRF-2025-0003", cancellationToken) && eastWhId > 0 && expressWhId > 0)
    {
        dbContext.StockTransfers.Add(new StockTransfer
        {
            TransferNumber = "TRF-2025-0003",
            FromWarehouseId = eastWhId,
            ToWarehouseId = expressWhId,
            Status = DocumentStatus.Approved,
            RequestDate = DateTime.UtcNow.AddHours(-6),
            CreatedByUserId = seedUserId,
            Lines = [new StockTransferLine { ProductId = productIds[2].Id, Quantity = 50 }]
        });
    }

    if (!await dbContext.InventoryTransactions.AnyAsync(cancellationToken) && centralWhId > 0 && productIds.Count > 0)
    {
        DateTime now = DateTime.UtcNow;
        dbContext.InventoryTransactions.AddRange(
            Txn(seedUserId, centralWhId, productIds[0].Id, 42, 42, InventoryTransactionType.OpeningStock, "Inventory", "OPEN-CEN-SCANNER", "Opening stock", now.AddDays(-30)),
            Txn(seedUserId, centralWhId, productIds[2].Id, 850, 850, InventoryTransactionType.OpeningStock, "Inventory", "OPEN-CEN-TAPE", "High stock — bulk receipt", now.AddDays(-28)),
            Txn(seedUserId, westWhId, productIds[6].Id, 8, 8, InventoryTransactionType.OpeningStock, "Inventory", "OPEN-WST-VEST", "Low stock baseline", now.AddDays(-25)),
            Txn(seedUserId, centralWhId, productIds[0].Id, 10, 52, InventoryTransactionType.GoodsReceipt, "GoodsReceipt", "GRN-2025-0001", "PO delivery received", now.AddDays(-4)),
            Txn(seedUserId, westWhId, productIds[6].Id, 100, 108, InventoryTransactionType.GoodsReceipt, "GoodsReceipt", "GRN-2025-0003", "Safety vest inbound", now.AddDays(-2)),
            Txn(seedUserId, westWhId, productIds[6].Id, -2, 106, InventoryTransactionType.Adjustment, "StockAdjustment", "ADJ-2025-0002", "Damaged write-off", now.AddDays(-2)),
            Txn(seedUserId, northWhId, productIds[5].Id, 15, 50, InventoryTransactionType.Adjustment, "StockAdjustment", "ADJ-2025-0003", "Audit found stock", now.AddDays(-1)),
            Txn(seedUserId, centralWhId, productIds[1].Id, -5, 13, InventoryTransactionType.TransferOut, "StockTransfer", "TRF-2025-0002", "Transfer to West", now.AddDays(-3)),
            Txn(seedUserId, westWhId, productIds[1].Id, 5, 5, InventoryTransactionType.TransferIn, "StockTransfer", "TRF-2025-0002", "Transfer from Central", now.AddDays(-3)),
            Txn(seedUserId, centralWhId, productIds[2].Id, -12, 838, InventoryTransactionType.Adjustment, "StockAdjustment", "ADJ-2025-0001", "Cycle count variance", now));
    }

    AppSetting? company = await dbContext.AppSettings.FirstOrDefaultAsync(x => x.Key == "CompanyName", cancellationToken);
    if (company is not null)
    {
        company.Value = "StockPulse OMS";
    }

    if (!await dbContext.AppSettings.AnyAsync(x => x.Key == "SeedDataVersion", cancellationToken))
    {
        dbContext.AppSettings.Add(new AppSetting
        {
            Key = "SeedDataVersion",
            Value = "2",
            Category = "System",
            Description = "Demo seed data version",
            CreatedByUserId = seedUserId
        });
    }

    await dbContext.SaveChangesAsync(cancellationToken);
}

    private static async Task SeedTimelineDataV3Async(WarehouseHubDbContext dbContext, CancellationToken cancellationToken)
    {
        int seedUserId = await dbContext.GetSeedSuperAdminIdAsync(cancellationToken);
        string? seedVersion = await dbContext.AppSettings.AsNoTracking()
            .Where(x => x.Key == "SeedDataVersion")
            .Select(x => x.Value)
            .FirstOrDefaultAsync(cancellationToken);

        if (seedVersion == "3")
        {
            return;
        }

        DateTime now = DateTime.UtcNow;
        DateTime lastMonth = now.AddMonths(-1);
        int centralWhId = await dbContext.Warehouses.Where(x => x.Code == "WH-CEN").Select(x => x.Id).FirstOrDefaultAsync(cancellationToken);
        int northWhId = await dbContext.Warehouses.Where(x => x.Code == "WH-NTH").Select(x => x.Id).FirstOrDefaultAsync(cancellationToken);
        int westWhId = await dbContext.Warehouses.Where(x => x.Code == "WH-WST").Select(x => x.Id).FirstOrDefaultAsync(cancellationToken);
        int eastWhId = await dbContext.Warehouses.Where(x => x.Code == "WH-EST").Select(x => x.Id).FirstOrDefaultAsync(cancellationToken);
        int techSupplierId = await dbContext.Suppliers.Where(x => x.Code == "SUP-TGI").Select(x => x.Id).FirstOrDefaultAsync(cancellationToken);
        int primeSupplierId = await dbContext.Suppliers.Where(x => x.Code == "SUP-PRM").Select(x => x.Id).FirstOrDefaultAsync(cancellationToken);
        var products = await dbContext.Products.OrderBy(x => x.Sku).Select(x => new { x.Id, x.Sku, x.UnitPrice }).ToListAsync(cancellationToken);

        if (products.Count < 4 || centralWhId == 0)
        {
            return;
        }

        async Task EnsurePo(string num, int supplierId, int whId, DocumentStatus status, DateTime date, int productIdx, int qty, decimal price)
        {
            if (await dbContext.PurchaseOrders.AnyAsync(x => x.OrderNumber == num, cancellationToken)) return;
            int idx = Math.Min(productIdx, products.Count - 1);
            dbContext.PurchaseOrders.Add(new PurchaseOrder
            {
                OrderNumber = num,
                SupplierId = supplierId,
                WarehouseId = whId,
                Status = status,
                OrderDate = date,
                TotalAmount = qty * price,
                CreatedByUserId = seedUserId,
                CreatedDate = date,
                Lines = [new PurchaseOrderLine { ProductId = products[idx].Id, Quantity = qty, UnitPrice = price }]
            });
        }

        await EnsurePo("PO-TML-0001", techSupplierId, centralWhId, DocumentStatus.Completed, lastMonth.AddDays(3), 0, 8, products[0].UnitPrice);
        await EnsurePo("PO-TML-0002", primeSupplierId, northWhId, DocumentStatus.Approved, lastMonth.AddDays(18), 2, 300, products[2].UnitPrice);
        await EnsurePo("PO-TML-0003", techSupplierId, westWhId, DocumentStatus.Pending, now.AddDays(-5), 1, 6, products[1].UnitPrice);
        await EnsurePo("PO-TML-0004", primeSupplierId, centralWhId, DocumentStatus.Approved, now.AddDays(-2), 2, 150, products[2].UnitPrice);
        await EnsurePo("PO-TML-0005", techSupplierId, eastWhId, DocumentStatus.Pending, now.AddDays(-1), 9, 25, products[Math.Min(9, products.Count - 1)].UnitPrice);

        await dbContext.SaveChangesAsync(cancellationToken);

        async Task EnsureGr(string num, int whId, DocumentStatus status, DateTime date, int productIdx, int qty)
        {
            if (await dbContext.GoodsReceipts.AnyAsync(x => x.ReceiptNumber == num, cancellationToken)) return;
            int idx = Math.Min(productIdx, products.Count - 1);
            dbContext.GoodsReceipts.Add(new GoodsReceipt
            {
                ReceiptNumber = num,
                WarehouseId = whId,
                Status = status,
                ReceivedDate = date,
                CreatedByUserId = seedUserId,
                CreatedDate = date,
                Lines = [new GoodsReceiptLine { ProductId = products[idx].Id, Quantity = qty }]
            });
        }

        await EnsureGr("GRN-TML-0001", centralWhId, DocumentStatus.Completed, lastMonth.AddDays(8), 0, 8);
        await EnsureGr("GRN-TML-0002", northWhId, DocumentStatus.Completed, lastMonth.AddDays(22), 2, 200);
        await EnsureGr("GRN-TML-0003", westWhId, DocumentStatus.Pending, now.AddDays(-3), 1, 6);
        await EnsureGr("GRN-TML-0004", centralWhId, DocumentStatus.Pending, now, 2, 100);

        async Task EnsureTransfer(string num, int from, int to, DocumentStatus status, DateTime date, int productIdx, int qty)
        {
            if (await dbContext.StockTransfers.AnyAsync(x => x.TransferNumber == num, cancellationToken)) return;
            int idx = Math.Min(productIdx, products.Count - 1);
            dbContext.StockTransfers.Add(new StockTransfer
            {
                TransferNumber = num,
                FromWarehouseId = from,
                ToWarehouseId = to,
                Status = status,
                RequestDate = date,
                CreatedByUserId = seedUserId,
                CreatedDate = date,
                Lines = [new StockTransferLine { ProductId = products[idx].Id, Quantity = qty }]
            });
        }

        await EnsureTransfer("TRF-TML-0001", centralWhId, northWhId, DocumentStatus.Completed, lastMonth.AddDays(10), 2, 50);
        await EnsureTransfer("TRF-TML-0002", westWhId, eastWhId, DocumentStatus.Approved, lastMonth.AddDays(25), 6, 20);
        await EnsureTransfer("TRF-TML-0003", centralWhId, westWhId, DocumentStatus.Pending, now.AddDays(-4), 1, 3);
        await EnsureTransfer("TRF-TML-0004", northWhId, centralWhId, DocumentStatus.Approved, now.AddDays(-1), 5, 10);

        async Task EnsureAdj(string num, int whId, DocumentStatus status, DateTime date, int productIdx, int change, string reason)
        {
            if (await dbContext.StockAdjustments.AnyAsync(x => x.AdjustmentNumber == num, cancellationToken)) return;
            int idx = Math.Min(productIdx, products.Count - 1);
            dbContext.StockAdjustments.Add(new StockAdjustment
            {
                AdjustmentNumber = num,
                WarehouseId = whId,
                Reason = reason,
                Status = status,
                AdjustmentDate = date,
                CreatedByUserId = seedUserId,
                CreatedDate = date,
                Lines = [new StockAdjustmentLine { ProductId = products[idx].Id, QuantityChange = change }]
            });
        }

        await EnsureAdj("ADJ-TML-0001", centralWhId, DocumentStatus.Completed, lastMonth.AddDays(12), 2, -8, "Last month cycle count variance");
        await EnsureAdj("ADJ-TML-0002", westWhId, DocumentStatus.Completed, lastMonth.AddDays(28), 6, -3, "Damaged packaging write-off");
        await EnsureAdj("ADJ-TML-0003", northWhId, DocumentStatus.Pending, now.AddDays(-2), 5, 12, "Audit found helmets in storage");
        await EnsureAdj("ADJ-TML-0004", eastWhId, DocumentStatus.Completed, now.AddDays(-1), 2, 25, "Current month stock reconciliation");

        await dbContext.SaveChangesAsync(cancellationToken);

        if (!await dbContext.InventoryTransactions.AnyAsync(x => x.ReferenceNumber == "ADJ-TML-0001", cancellationToken))
        {
            dbContext.InventoryTransactions.AddRange(
                Txn(seedUserId, centralWhId, products[2].Id, -8, 830, InventoryTransactionType.Adjustment, "StockAdjustment", "ADJ-TML-0001", "Last month cycle count variance", lastMonth.AddDays(12)),
                Txn(seedUserId, westWhId, products[Math.Min(6, products.Count - 1)].Id, -3, 103, InventoryTransactionType.Adjustment, "StockAdjustment", "ADJ-TML-0002", "Damaged packaging write-off", lastMonth.AddDays(28)),
                Txn(seedUserId, eastWhId, products[2].Id, 25, 875, InventoryTransactionType.Adjustment, "StockAdjustment", "ADJ-TML-0004", "Current month stock reconciliation", now.AddDays(-1)),
                Txn(seedUserId, centralWhId, products[0].Id, 8, 60, InventoryTransactionType.GoodsReceipt, "GoodsReceipt", "GRN-TML-0001", "Inbound from PO-TML-0001", lastMonth.AddDays(8)),
                Txn(seedUserId, northWhId, products[2].Id, 200, 295, InventoryTransactionType.GoodsReceipt, "GoodsReceipt", "GRN-TML-0002", "Bulk tape receipt", lastMonth.AddDays(22)),
                Txn(seedUserId, centralWhId, products[2].Id, -50, 780, InventoryTransactionType.TransferOut, "StockTransfer", "TRF-TML-0001", "Transfer to North", lastMonth.AddDays(10)),
                Txn(seedUserId, northWhId, products[2].Id, 50, 345, InventoryTransactionType.TransferIn, "StockTransfer", "TRF-TML-0001", "Transfer from Central", lastMonth.AddDays(10)));
        }

        AppSetting? version = await dbContext.AppSettings.FirstOrDefaultAsync(x => x.Key == "SeedDataVersion", cancellationToken);
        if (version is null)
        {
            dbContext.AppSettings.Add(new AppSetting { Key = "SeedDataVersion", Value = "3", Category = "System", Description = "Demo seed data version", CreatedByUserId = seedUserId });
        }
        else
        {
            version.Value = "3";
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static User CreateUser(string userName, string email, string _, string firstName, string lastName, string phone) =>
        new()
        {
            UserName = userName,
            Email = email,
            FirstName = firstName,
            LastName = lastName,
            Phone = phone,
        };

    private static InventoryTransaction Txn(
        int createdByUserId,
        int warehouseId, int productId, int change, int after,
        InventoryTransactionType type, string refType, string refNum, string notes, DateTime when) =>
        new()
        {
            WarehouseId = warehouseId,
            ProductId = productId,
            QuantityChange = change,
            QuantityAfter = after,
            TransactionType = type,
            ReferenceType = refType,
            ReferenceNumber = refNum,
            Notes = notes,
            CreatedByUserId = createdByUserId,
            CreatedDate = when
        };

    private static void AssignPermissions(WarehouseHubDbContext dbContext, int roleId, IEnumerable<int> permissionIds) =>
        dbContext.RolePermissions.AddRange(permissionIds.Select(pid => new RolePermission { RoleId = roleId, PermissionId = pid }));
}
