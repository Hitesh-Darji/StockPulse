# WarehouseHub — Backend Documentation

ASP.NET Core 10 REST API for **StockPulse OMS / WarehouseHub**. Clean Architecture, EF Core, SQL Server, JWT authentication, database-driven RBAC.

**Source code:** `src/WarehouseHub.API/`

---

## Tech Stack

| Layer | Technology |
|-------|------------|
| Runtime | .NET 10 |
| Web | ASP.NET Core Web API |
| ORM | Entity Framework Core 10 |
| Database | SQL Server |
| Auth | JWT Bearer + refresh tokens (stored in DB) |
| Validation | FluentValidation |
| Logging | Serilog |
| API docs | Swagger / OpenAPI (Development) |
| Versioning | `/api/v1/...` |

---

## Solution Projects

```
src/WarehouseHub.API            → Controllers, middleware, Swagger, startup
src/WarehouseHub.Application    → Validators, abstractions, password policy
src/WarehouseHub.Domain         → Entities, enums, BaseEntity
src/WarehouseHub.Infrastructure → EF Core, migrations, AuthService, seeding
src/WarehouseHub.Shared         → ApiResponse wrapper, shared contracts
```

---

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- SQL Server (LocalDB, Express, or full instance)

---

## Quick Start

From the repository root:

```powershell
dotnet restore WarehouseHub.sln
dotnet run --project src/WarehouseHub.API
```

| Endpoint | URL |
|----------|-----|
| API base | http://localhost:5027 |
| Swagger UI | http://localhost:5027/swagger |
| Health check | http://localhost:5027/health |

On startup the API automatically applies EF Core migrations and runs `DataSeeder` (demo users, roles, permissions, master data, sample transactions).

---

## Configuration

Edit `src/WarehouseHub.API/appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=WarehouseHubDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
  },
  "Jwt": {
    "Issuer": "WarehouseHub",
    "Audience": "WarehouseHubClients",
    "SecretKey": "WarehouseHub-Super-Secret-Key-Change-In-Production-2026",
    "AccessTokenMinutes": 30,
    "AccessTokenRememberMeDays": 7,
    "RefreshTokenDays": 1,
    "RefreshTokenRememberMeDays": 30
  }
}
```

---

## Demo Credentials

| Username | Password | Role |
|----------|----------|------|
| superadmin | SuperAdmin@123 | Super Admin (full access) |
| admin | Admin@123 | Admin |
| whmanager | Manager@123 | Warehouse Manager |
| inventory | Inventory@123 | Inventory Manager |
| purchase | Purchase@123 | Purchase Manager |
| staff1 | Staff@123 | Staff |
| viewer | Viewer@123 | Viewer (read-only) |

---

## API Response Format

```json
{
  "success": true,
  "message": "Login successful.",
  "data": { },
  "errors": [],
  "traceId": "...",
  "timestamp": "2026-06-25T12:00:00Z"
}
```

Paged lists return `data.items` and `data.totalCount`.

---

## Authentication (`/api/v1/auth`)

| Method | Route | Description |
|--------|-------|-------------|
| POST | `/login` | Returns `accessToken`, `refreshToken`, `passwordExpired` |
| POST | `/refresh` | Rotate refresh token |
| POST | `/logout` | Revoke current refresh token |
| POST | `/logout-all` | Revoke all sessions |
| POST | `/forgot-password` | Request reset token (demo: token in response) |
| POST | `/reset-password` | Reset password with token |
| GET | `/sessions` | List active sessions |

**Security:** lockout (5 fails → 15 min), password complexity, password history (last 5), password expiry, login history, token version on logout-all.

---

## Authorization

Database-driven permissions via `[HasPermission("Module.Action")]`.

Examples: `Warehouse.View`, `Product.Create`, `Purchase.Approve`, `Users.Edit`.

---

## API Modules

All routes prefixed with `/api/v1`.

### Dashboard

| GET | Description |
|-----|-------------|
| `/dashboard/summary` | KPI counts |
| `/dashboard/inventory-by-category` | Chart data |
| `/dashboard/inventory-by-warehouse` | Warehouse breakdown |
| `/dashboard/stock-health` | Low / normal / high stock |
| `/dashboard/monthly-purchases` | Purchases by month |
| `/dashboard/monthly-stock-movement` | Movements by month |
| `/dashboard/document-pipeline` | Pending / approved / completed |
| `/dashboard/recent-movements` | Latest transactions |

### Master Data

| Controller | Operations |
|------------|------------|
| `/warehouses` | List, get, create, update, soft delete |
| `/categories` | List, create, update, soft delete |
| `/suppliers` | List, create, update, soft delete |
| `/products` | List, create, update, soft delete |
| `/inventory` | List, get, create, update, soft delete |

### Operations

| Controller | Workflow |
|------------|----------|
| `/purchase-orders` | CRUD + approve |
| `/goods-receipts` | CRUD + complete (updates stock) |
| `/stock-transfers` | CRUD + approve / reject / complete |
| `/stock-adjustments` | CRUD + complete |
| `/inventory-transactions` | Paged list; filter by `transactionType` |

### Admin & System

| Controller | Description |
|------------|-------------|
| `/users` | CRUD, activate/deactivate, lock/unlock, reset password, login history |
| `/roles` | CRUD, clone, permissions grid |
| `/permissions` | CRUD |
| `/settings` | Get all, update |
| `/notifications` | List, unread count, mark read, delete |
| `/audit-logs` | Paged audit trail |
| `/profile` | Get/update profile, change password |
| `/search` | Global search |
| `/reports` | Valuation, low stock, pending docs, movement |

---

## Audit Trail

`BaseEntity` stores `CreatedByUserId`, `UpdatedByUserId`, `DeletedByUserId` plus UTC dates.

- **Writes:** `EntityAuditExtensions` sets user IDs from JWT
- **Reads:** `AuditUserResolver` returns display names as `createdBy` in API responses
- **Migration:** `AuditUserIdColumns` — backfills from `superadmin`, drops legacy string columns

---

## Database & Migrations

```powershell
# Apply manually
dotnet ef database update `
  --project src/WarehouseHub.Infrastructure/WarehouseHub.Infrastructure.csproj `
  --startup-project src/WarehouseHub.API/WarehouseHub.API.csproj

# Add new migration
dotnet ef migrations add YourMigrationName `
  --project src/WarehouseHub.Infrastructure/WarehouseHub.Infrastructure.csproj `
  --startup-project src/WarehouseHub.API/WarehouseHub.API.csproj
```

Fresh seed: drop `WarehouseHubDb` and restart the API.

---

## Verify Backend Works

```powershell
# 1. Build
dotnet build WarehouseHub.sln -c Release

# 2. Health
Invoke-RestMethod http://localhost:5027/health

# 3. Login
$body = @{ userName = "superadmin"; password = "SuperAdmin@123" } | ConvertTo-Json
$r = Invoke-RestMethod -Method POST -Uri "http://localhost:5027/api/v1/auth/login" -ContentType "application/json" -Body $body
$headers = @{ Authorization = "Bearer $($r.data.accessToken)" }

# 4. Categories with audit fields
Invoke-RestMethod -Uri "http://localhost:5027/api/v1/categories?pageNumber=1&pageSize=10" -Headers $headers

# 5. Inventory log filter
Invoke-RestMethod -Uri "http://localhost:5027/api/v1/inventory-transactions?transactionType=GoodsReceipt&pageNumber=1&pageSize=10" -Headers $headers

# 6. Dashboard
Invoke-RestMethod -Uri "http://localhost:5027/api/v1/dashboard/summary" -Headers $headers
```

---

## Troubleshooting

| Issue | Solution |
|-------|----------|
| SQL connection failed | Start SQL Server; check `appsettings.json` |
| Port 5027 in use | Stop other `dotnet` processes |
| Migration error | Run `dotnet ef database update` manually |
| 401 | Token expired — refresh or re-login |
| 403 | Missing permission — use `superadmin` |

---

## See Also

- [FRONTEND.md](./FRONTEND.md) — React UI documentation
- [README.md](./README.md) — Project overview
