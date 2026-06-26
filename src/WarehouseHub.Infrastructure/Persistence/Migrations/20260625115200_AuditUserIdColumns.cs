using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WarehouseHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AuditUserIdColumns : Migration
    {
        private static readonly string[] AuditTables =
        [
            "Warehouses",
            "Users",
            "Suppliers",
            "StockTransfers",
            "StockAdjustments",
            "Roles",
            "RefreshTokens",
            "PurchaseOrders",
            "Products",
            "Permissions",
            "PasswordResetTokens",
            "PasswordHistories",
            "Notifications",
            "LoginHistories",
            "InventoryTransactions",
            "InventoryItems",
            "GoodsReceipts",
            "Categories",
            "AuditLogs",
            "AppSettings"
        ];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (string table in AuditTables)
            {
                migrationBuilder.AddColumn<int>(
                    name: "CreatedByUserId",
                    table: table,
                    type: "int",
                    nullable: true);

                migrationBuilder.AddColumn<int>(
                    name: "DeletedByUserId",
                    table: table,
                    type: "int",
                    nullable: true);

                migrationBuilder.AddColumn<int>(
                    name: "UpdatedByUserId",
                    table: table,
                    type: "int",
                    nullable: true);
            }

            string backfillSql = """
                DECLARE @SeedUserId INT = (SELECT TOP 1 Id FROM Users WHERE UserName = N'superadmin' ORDER BY Id);
                IF @SeedUserId IS NULL SET @SeedUserId = (SELECT TOP 1 Id FROM Users ORDER BY Id);
                """;

            foreach (string table in AuditTables)
            {
                backfillSql += $"""

                    UPDATE [{table}] SET CreatedByUserId = COALESCE(
                        (SELECT TOP 1 u.Id FROM Users u
                         WHERE u.UserName = [{table}].CreatedBy
                            OR (u.FirstName + N' ' + u.LastName) = [{table}].CreatedBy),
                        @SeedUserId)
                    WHERE CreatedBy IS NOT NULL AND LTRIM(RTRIM(CreatedBy)) <> N'';

                    UPDATE [{table}] SET UpdatedByUserId = COALESCE(
                        (SELECT TOP 1 u.Id FROM Users u
                         WHERE u.UserName = [{table}].UpdatedBy
                            OR (u.FirstName + N' ' + u.LastName) = [{table}].UpdatedBy),
                        @SeedUserId)
                    WHERE UpdatedBy IS NOT NULL AND LTRIM(RTRIM(UpdatedBy)) <> N'';

                    UPDATE [{table}] SET DeletedByUserId = COALESCE(
                        (SELECT TOP 1 u.Id FROM Users u
                         WHERE u.UserName = [{table}].DeletedBy
                            OR (u.FirstName + N' ' + u.LastName) = [{table}].DeletedBy),
                        @SeedUserId)
                    WHERE DeletedBy IS NOT NULL AND LTRIM(RTRIM(DeletedBy)) <> N'';

                    UPDATE [{table}] SET CreatedByUserId = @SeedUserId WHERE CreatedByUserId IS NULL;
                    """;
            }

            migrationBuilder.Sql(backfillSql);

            foreach (string table in AuditTables)
            {
                migrationBuilder.DropColumn(name: "CreatedBy", table: table);
                migrationBuilder.DropColumn(name: "DeletedBy", table: table);
                migrationBuilder.DropColumn(name: "UpdatedBy", table: table);
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (string table in AuditTables)
            {
                migrationBuilder.DropColumn(name: "CreatedByUserId", table: table);
                migrationBuilder.DropColumn(name: "DeletedByUserId", table: table);
                migrationBuilder.DropColumn(name: "UpdatedByUserId", table: table);
            }

            foreach (string table in AuditTables)
            {
                migrationBuilder.AddColumn<string>(
                    name: "CreatedBy",
                    table: table,
                    type: "nvarchar(max)",
                    nullable: true);

                migrationBuilder.AddColumn<string>(
                    name: "DeletedBy",
                    table: table,
                    type: "nvarchar(max)",
                    nullable: true);

                migrationBuilder.AddColumn<string>(
                    name: "UpdatedBy",
                    table: table,
                    type: "nvarchar(max)",
                    nullable: true);
            }
        }
    }
}
