# WarehouseHub

Enterprise Warehouse Management Platform — Clean Architecture, ASP.NET Core 10, EF Core, SQL Server, React + TypeScript.

## Overview

WarehouseHub is a full-stack WMS POC with JWT authentication, database-driven RBAC, master-data CRUD, operational read views, dashboard analytics, audit trail, and admin tooling for users, roles, and permissions.

## Features

### Authentication
| Feature | Status |
|---------|--------|
| JWT access token | Implemented |
| Refresh token rotation | Implemented (`POST /auth/refresh`, stored in DB, rotated on use) |
| Remember Me | Implemented (longer JWT + refresh token lifetime) |
| Logout | Implemented (revokes refresh token server-side) |
| Logout all devices | Implemented (`POST /auth/logout-all`) |
| Forgot password | Implemented (demo returns token in API response; wire email in production) |
| Reset password | Implemented |
| Change password | Implemented (profile + admin reset) |
| Password history (last 5) | Implemented |
| Password complexity | Implemented (8+ chars, upper, lower, digit, special) |
| Password expiry | Implemented (configurable via `PasswordExpiryDays` setting) |
| Account lockout | Implemented (5 failed attempts → 15 min lockout) |
| Login history | Implemented (written on every attempt, viewable per user) |
| Device / browser tracking | Implemented (IP, browser, device on login & sessions) |
| Session tracking | Implemented (active refresh tokens = sessions) |
| **Password hashing** | **PBKDF2 via ASP.NET Identity `PasswordHasher`** |

### Authorization
- Dynamic DB-driven permissions (`Users`, `Roles`, `Permissions`, `UserRoles`, `RolePermissions`)
- Custom `[HasPermission("Module.Action")]` — no hardcoded roles
- JWT carries permission claims; UI hides menu items and buttons by permission

### Role Management UI
- Create / Edit / Delete (soft) role
- Clone role
- Enable / disable role
- Assign permissions via **checkbox grid** (grouped by module)
- Search + server pagination

### User Management UI
- Create / Edit / Delete (soft) user
- Activate / Deactivate, Lock / Unlock toolbar actions
- Reset password dialog
- Assign multiple roles via **checkbox list**
- Login history dialog
- Search + server pagination + CSV export

### Modules
Dashboard, Warehouses, Categories, Products, Suppliers, Inventory, Purchase Orders, Goods Receipt, Stock Transfers, Stock Adjustments, Reports, Users, Roles, Permissions, Settings, Audit Logs, Notifications, Profile.

### Dashboard
- KPI cards: Products, Warehouses, Suppliers, Inventory Value, Low Stock, Pending Transfers, Pending Purchases
- Bar charts: Inventory by Category, Monthly Purchases, Monthly Stock Movement

### Cross-cutting
- Global search (header — products, warehouses, users, POs)
- Server pagination (Users, Roles, Warehouses; extendable to other grids)
- Per-page search + CSV export on master/admin pages
- Soft delete with confirm dialog + toast feedback
- Serilog structured logging
- Audit log entity + API
- Standard API wrapper: `Success`, `Message`, `Data`, `Errors`, `TraceId`, `Timestamp`

### Planned / partial (enterprise follow-up)
- Excel/PDF server export
- Product image upload
- Column sorting & advanced filters on all grids
- Create/approve workflows for PO, GR, Transfers, Adjustments
- Email delivery for password reset
- Swagger request/response examples

## Architecture

```
WarehouseHub.API          → Controllers, middleware, Swagger
WarehouseHub.Application  → Validators, abstractions, password policy
WarehouseHub.Domain       → Entities, enums
WarehouseHub.Infrastructure → EF Core, AuthService, JWT, seeding
WarehouseHub.Shared       → ApiResponse, contracts
WarehouseHub.Web          → React + MUI frontend
```

## Folder Structure

```
WarehouseHub.sln
src/WarehouseHub.API
src/WarehouseHub.Application
src/WarehouseHub.Domain
src/WarehouseHub.Infrastructure
src/WarehouseHub.Shared
src/WarehouseHub.Web
tests/WarehouseHub.Tests
docs/
```

## Database

- **Provider:** SQL Server
- **Connection:** `src/WarehouseHub.API/appsettings.json` → `ConnectionStrings:DefaultConnection`
- Migrations apply automatically on API startup
- Soft-delete global query filters on all major entities

### ER Diagram (simplified)

```mermaid
erDiagram
    Users ||--o{ UserRoles : has
    Roles ||--o{ UserRoles : assigned
    Roles ||--o{ RolePermissions : has
    Permissions ||--o{ RolePermissions : granted
    Users ||--o{ RefreshTokens : sessions
    Users ||--o{ LoginHistories : logs
    Users ||--o{ PasswordHistories : history
    Warehouses ||--o{ InventoryItems : stores
    Products ||--o{ InventoryItems : stocked
    Categories ||--o{ Products : categorizes
    Suppliers ||--o{ Products : supplies
    PurchaseOrders ||--o{ PurchaseOrderLines : contains
```

## Setup & Run Locally

### Prerequisites
- .NET 10 SDK
- SQL Server (LocalDB or full instance)
- Node.js 20+

### Backend
```powershell
dotnet restore WarehouseHub.sln
dotnet run --project src/WarehouseHub.API
```
- API: http://localhost:5027
- Swagger: http://localhost:5027/swagger
- Health: http://localhost:5027/health

### Frontend
```powershell
cd src/WarehouseHub.Web
npm install
npm run dev
```
- UI: http://localhost:5173 (proxies `/api` to backend)

### Apply Migrations Manually (optional)
```powershell
dotnet ef database update --project src/WarehouseHub.Infrastructure --startup-project src/WarehouseHub.API
```

### Fresh Seed Data
Seeder runs only when `Users` table is empty. To re-seed:
1. Drop database `WarehouseHubDb`, or delete all users
2. Restart API (migrations + seed run automatically)

## Demo Credentials

Passwords are **hashed in DB**. Plaintext shown here for login only.

| Username | Password | Role |
|----------|----------|------|
| superadmin | SuperAdmin@123 | Super Admin |
| admin | Admin@123 | Admin |
| whmanager | Manager@123 | Warehouse Manager |
| inventory | Inventory@123 | Inventory Manager |
| purchase | Purchase@123 | Purchase Manager |
| staff1 | Staff@123 | Staff |
| viewer | Viewer@123 | Viewer |

**Note:** Existing databases with old plaintext passwords are auto-upgraded to hashed passwords on next successful login.

## Screenshots

| Screen | Placeholder |
|--------|-------------|
| Dashboard | _add screenshot_ |
| Role permissions (checkbox grid) | _add screenshot_ |
| User management | _add screenshot_ |

## Troubleshooting

| Issue | Fix |
|-------|-----|
| SQL connection failed | Verify SQL Server running; update connection string |
| Port 5027 in use | `Get-Process -Name dotnet` and stop old API process |
| Login fails after upgrade | Drop DB and restart, or login once to migrate plaintext → hash |
| 403 on pages | User role lacks permission; login as `superadmin` |
| CORS / API errors from UI | Use Vite dev server (`npm run dev`), not file:// |
| Migration errors | Ensure DB user can CREATE/ALTER schema |

## Build Verification

```powershell
dotnet build WarehouseHub.sln -c Release
cd src/WarehouseHub.Web && npm run build
```
