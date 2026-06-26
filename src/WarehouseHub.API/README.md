# WarehouseHub API (Backend)

ASP.NET Core 10 REST API for the **StockPulse OMS / WarehouseHub** warehouse management platform. Built with Clean Architecture, EF Core, SQL Server, JWT authentication, and database-driven RBAC.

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
| Versioning | ASP.NET API Versioning (`/api/v1/...`) |

---

## Solution Projects

```
WarehouseHub.API            → Controllers, middleware, Swagger, startup
WarehouseHub.Application    → Validators, abstractions, password policy
WarehouseHub.Domain         → Entities, enums, BaseEntity
WarehouseHub.Infrastructure → EF Core DbContext, migrations, AuthService, seeding
WarehouseHub.Shared         → ApiResponse wrapper, shared contracts
```

---

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- SQL Server (LocalDB, Express, or full instance)
- Optional: [EF Core CLI](https://learn.microsoft.com/ef/core/cli/dotnet) for manual migrations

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

On startup the API will:

1. Apply pending EF Core migrations automatically
2. Run `DataSeeder` (demo users, roles, permissions, master data, sample transactions)

---

## Configuration

Edit `appsettings.json`:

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

Change `DefaultConnection` if your SQL Server instance or database name differs.

---

## Demo Credentials

Passwords are **hashed in the database** (PBKDF2 via ASP.NET Identity `PasswordHasher`).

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

All endpoints return a consistent wrapper:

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

Paged list endpoints return `data.items` and `data.totalCount`.

---

## Authentication Endpoints

Base route: `/api/v1/auth`

| Method | Route | Description |
|--------|-------|-------------|
| POST | `/login` | Login — returns `accessToken`, `refreshToken`, `passwordExpired` |
| POST | `/refresh` | Rotate refresh token and issue new access token |
| POST | `/logout` | Revoke current refresh token (requires JWT) |
| POST | `/logout-all` | Revoke all sessions for the user (requires JWT) |
| POST | `/forgot-password` | Request reset token (demo: token returned in response) |
| POST | `/reset-password` | Reset password with token |
| GET | `/sessions` | List active refresh-token sessions (requires JWT) |

**Security features**

- Account lockout after 5 failed attempts (15 minutes)
- Password complexity (8+ chars, upper, lower, digit, special)
- Password history (last 5 passwords cannot be reused)
- Password expiry via `PasswordExpiryDays` app setting
- Login history (IP, browser, device) on every attempt
- Token version invalidation on logout-all

---

## Authorization

Permissions are stored in the database (`Permissions`, `RolePermissions`, `UserRoles`).

Controllers use `[HasPermission("Module.Action")]` — no hardcoded role checks.

Example permission codes: `Warehouse.View`, `Product.Create`, `Purchase.Approve`, `Users.Edit`.

JWT access tokens include permission claims. The frontend hides UI elements based on the same codes.

---

## Module Endpoints

All routes are prefixed with `/api/v1`.

### Dashboard (`/dashboard`)

| GET | Description |
|-----|-------------|
| `/summary` | KPI counts: products, warehouses, suppliers, inventory value, low/high/normal stock, pending documents, movements today |
| `/inventory-by-category` | Bar chart data |
| `/inventory-by-warehouse` | Warehouse quantity breakdown |
| `/stock-health` | Low / normal / high stock counts |
| `/monthly-purchases` | Purchase totals by month |
| `/monthly-stock-movement` | Movement count by month |
| `/document-pipeline` | Pending / approved / completed per document type |
| `/recent-movements` | Latest inventory transactions |

### Master Data

| Controller | CRUD | Notes |
|------------|------|-------|
| `/warehouses` | GET list, GET by id, POST, PUT, DELETE | Soft delete |
| `/categories` | GET list, POST, PUT, DELETE | |
| `/suppliers` | GET list, POST, PUT, DELETE | |
| `/products` | GET list, POST, PUT, DELETE | Linked to category & supplier |
| `/inventory` | GET list, GET by id, POST, PUT, DELETE | Stock levels per warehouse/product |

### Operations

| Controller | Endpoints | Workflow |
|------------|-----------|----------|
| `/purchase-orders` | CRUD + `POST /{id}/approve` | Pending → Approved |
| `/goods-receipts` | CRUD + `POST /{id}/complete` | Updates inventory on complete |
| `/stock-transfers` | CRUD + approve / reject / complete | Moves stock between warehouses |
| `/stock-adjustments` | CRUD + `POST /{id}/complete` | Quantity corrections |
| `/inventory-transactions` | GET list (paged) | Full stock movement history; filter by `transactionType` |

### Admin & System

| Controller | Description |
|------------|-------------|
| `/users` | CRUD, activate/deactivate, lock/unlock, reset password, login history, role assignment |
| `/roles` | CRUD, clone, enable/disable, permission checkbox grid (GET/PUT permissions) |
| `/permissions` | CRUD for permission definitions |
| `/settings` | GET all, PUT by id (company name, currency, security settings, etc.) |
| `/notifications` | GET list, unread count, mark read, delete |
| `/audit-logs` | GET paged audit trail |
| `/profile` | GET/PUT profile, change password |
| `/search` | Global search (products, warehouses, users, POs) |
| `/reports` | Inventory valuation, low stock, pending documents, monthly movement |

---

## Audit Trail (User IDs)

Entities inherit from `BaseEntity` with:

| Field | Purpose |
|-------|---------|
| `CreatedByUserId` | User who created the record |
| `UpdatedByUserId` | User who last updated |
| `DeletedByUserId` | User who soft-deleted |
| `CreatedDate`, `UpdatedDate`, `DeletedDate` | UTC timestamps |
| `IsDeleted` | Soft-delete flag |
| `RowVersion` | Optimistic concurrency |

**Write path:** `EntityAuditExtensions.ApplyCreated/Updated/Deleted` sets user IDs from the JWT.

**Read path:** `AuditUserResolver` resolves user IDs to display names (e.g. `Super Admin`) in list/detail API responses as `createdBy`, `updatedBy`.

**Migration:** `AuditUserIdColumns` adds `*UserId` columns, backfills existing rows from the `superadmin` user, and removes legacy string `CreatedBy`/`UpdatedBy`/`DeletedBy` columns.

**Seed data:** All demo records are attributed to `superadmin`.

---

## Database & Migrations

- Provider: SQL Server
- DbContext: `WarehouseHubDbContext`
- Global query filters: soft-deleted rows excluded by default
- Migrations folder: `WarehouseHub.Infrastructure/Persistence/Migrations/`

### Apply migrations manually

```powershell
dotnet ef database update `
  --project src/WarehouseHub.Infrastructure/WarehouseHub.Infrastructure.csproj `
  --startup-project src/WarehouseHub.API/WarehouseHub.API.csproj
```

### Add a new migration

```powershell
dotnet ef migrations add YourMigrationName `
  --project src/WarehouseHub.Infrastructure/WarehouseHub.Infrastructure.csproj `
  --startup-project src/WarehouseHub.API/WarehouseHub.API.csproj
```

### Re-seed demo data

The seeder runs supplemental scripts when users already exist (`SupplementDemoDataAsync`, `SeedTimelineDataV3Async`). For a completely fresh database, drop `WarehouseHubDb` and restart the API.

---

## Verify Everything Works

### 1. Build

```powershell
dotnet build WarehouseHub.sln -c Release
```

Expected: `Build succeeded` with 0 errors.

### 2. Health check

```powershell
Invoke-RestMethod http://localhost:5027/health
```

Expected: `Healthy`.

### 3. Login (Swagger or curl)

```powershell
$body = @{ userName = "superadmin"; password = "SuperAdmin@123" } | ConvertTo-Json
Invoke-RestMethod -Method POST -Uri "http://localhost:5027/api/v1/auth/login" `
  -ContentType "application/json" -Body $body
```

Expected: `success: true`, `accessToken` and `refreshToken` in `data`.

### 4. List categories with audit fields

```powershell
$token = "<paste accessToken>"
$headers = @{ Authorization = "Bearer $token" }
Invoke-RestMethod -Uri "http://localhost:5027/api/v1/categories?pageNumber=1&pageSize=10" -Headers $headers
```

Expected: each item has `createdDate` and `createdBy` (display name, not raw user id).

### 5. Inventory log filter

```powershell
Invoke-RestMethod -Uri "http://localhost:5027/api/v1/inventory-transactions?transactionType=GoodsReceipt&pageNumber=1&pageSize=10" -Headers $headers
```

Expected: only `GoodsReceipt` transaction types returned.

### 6. Dashboard summary

```powershell
Invoke-RestMethod -Uri "http://localhost:5027/api/v1/dashboard/summary" -Headers $headers
```

Expected: non-zero counts for products, warehouses, suppliers after seeding.

### 7. Permission enforcement

Login as `viewer` / `Viewer@123` and call `POST /api/v1/categories`.

Expected: `403 Forbidden` (viewer has View only).

---

## Cross-Cutting Features

| Feature | Implementation |
|---------|----------------|
| Soft delete | `IsDeleted` + global query filter |
| Pagination | `pageNumber`, `pageSize`, `search` query params |
| CORS | Allows `http://localhost:5173` for Vite dev server |
| Rate limiting | ASP.NET rate limiter middleware |
| Exception handling | `GlobalExceptionMiddleware` → standard `ApiResponse` |
| Compression | Response compression enabled |
| Enum serialization | JSON enums as strings (`GoodsReceipt`, `Pending`, etc.) |

---

## Project Structure

```
src/WarehouseHub.API/
├── Controllers/v1/          # Versioned API controllers
├── Extensions/              # EntityAuditExtensions, claims helpers
├── Filters/                 # Validation filter
├── Middleware/              # Global exception handler
├── Validation/              # FluentValidation request validators
├── Properties/
│   └── launchSettings.json  # Ports 5027 (http) / 7057 (https)
├── Program.cs               # Startup, JWT, CORS, migrate + seed
└── appsettings.json         # Connection string, JWT, Serilog
```

---

## Troubleshooting

| Issue | Solution |
|-------|----------|
| SQL connection failed | Start SQL Server; verify connection string in `appsettings.json` |
| Port 5027 in use | Stop other `dotnet` processes or change port in `launchSettings.json` |
| Migration error | Ensure DB user can CREATE/ALTER schema; run `dotnet ef database update` manually |
| 401 Unauthorized | Token expired — call `/auth/refresh` or login again |
| 403 Forbidden | User lacks permission — login as `superadmin` or assign role permissions |
| Empty `createdBy` on old rows | Re-run migration `AuditUserIdColumns` or restart API after migration |
| Seeder crash on product index | Fixed in `SeedTimelineDataV3Async` — rebuild and restart |

---

## Related Documentation

- Frontend README: `../WarehouseHub.Web/README.md`
- Root project overview: `../../README.md`
