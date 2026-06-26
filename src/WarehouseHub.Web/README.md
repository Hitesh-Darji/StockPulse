# WarehouseHub Web (Frontend)

React 19 + TypeScript single-page application for **StockPulse OMS / WarehouseHub**. Material UI (MUI) components, JWT auth, permission-aware navigation, paginated data grids, dashboard charts, and CSV export.

---

## Tech Stack

| Area | Technology |
|------|------------|
| UI framework | React 19 |
| Language | TypeScript |
| Build tool | Vite 8 |
| Component library | MUI (Material UI) 9 |
| Routing | React Router 7 |
| HTTP client | Axios |
| Forms | React Hook Form + Zod |
| Linting | oxlint |

---

## Prerequisites

- Node.js 20+
- npm
- Backend API running at **http://localhost:5027** (see `../WarehouseHub.API/README.md`)

---

## Quick Start

```powershell
cd src/WarehouseHub.Web
npm install
npm run dev
```

| URL | Purpose |
|-----|---------|
| http://localhost:5173 | Application UI |
| `/api/*` (proxied) | Forwarded to `http://localhost:5027` via Vite proxy |

### Other scripts

```powershell
npm run build    # Production build (tsc + vite build)
npm run preview  # Preview production build locally
npm run lint     # Run oxlint
```

---

## Demo Login

| Username | Password | Best for testing |
|----------|----------|------------------|
| superadmin | SuperAdmin@123 | All modules, all actions |
| admin | Admin@123 | Admin workflows |
| whmanager | Manager@123 | Warehouse & inventory |
| viewer | Viewer@123 | Read-only (buttons hidden) |

---

## Application Routes

| Path | Page | Permission (menu) |
|------|------|-------------------|
| `/login` | Login | Public |
| `/forgot-password` | Forgot password | Public |
| `/reset-password` | Reset password | Public |
| `/` | Dashboard | Dashboard.View |
| `/warehouses` | Warehouses | Warehouse.View |
| `/categories` | Categories | Category.View |
| `/suppliers` | Suppliers | Supplier.View |
| `/products` | Products | Product.View |
| `/inventory` | Inventory levels | Inventory.View |
| `/inventory-log` | Stock movement history | Inventory.View |
| `/purchase-orders` | Purchase orders | Purchase.View |
| `/goods-receipts` | Goods receipts | GoodsReceipt.View |
| `/stock-transfers` | Stock transfers | Transfer.View |
| `/stock-adjustments` | Stock adjustments | Transfer.View |
| `/reports` | Reports | Reports.View |
| `/notifications` | Notifications | All authenticated users |
| `/audit-logs` | Audit logs | Audit.View |
| `/settings` | App settings | Settings.View |
| `/profile` | User profile | All authenticated users |
| `/users` | User management | Users.View |
| `/roles` | Role management | Roles.View |
| `/permissions` | Permission definitions | Permissions.View |

Protected routes require a valid JWT. Menu items and action buttons are hidden when the user lacks the required permission.

---

## Features Overview

### Authentication & Session

- Login with username/password and optional **Remember Me**
- JWT stored in memory + refresh token in `localStorage`
- Automatic token refresh on 401
- Logout (revokes refresh token) and **Logout all devices**
- Forgot password / reset password flows
- Profile page: edit name, email, phone; change password
- Password expiry warning after login when applicable

### Layout & UX

- Collapsible sidebar navigation grouped by module
- **Light / dark theme** toggle (persisted)
- **Page background watermark** on all screens (`PageBackground` component)
- Global header search (products, warehouses, users, purchase orders)
- Notification bell with unread count badge
- Toast feedback on create / update / delete / workflow actions
- Confirm dialog before soft deletes

### Dashboard (redesigned)

Classic, modern layout with focused sections:

1. **Welcome banner** — greeting and quick context
2. **4 KPI cards** — products, warehouses, suppliers, inventory value
3. **Stock health** — low / normal / high stock counts
4. **Pending actions** — transfers, purchases, receipts, adjustments
5. **Charts** — inventory by category, by warehouse, stock health pie, monthly purchases, monthly movement line chart
6. **Document pipeline** — pending / approved / completed per document type
7. **Recent movements** — latest inventory transactions table

### List Pages (all major modules)

Every list screen includes:

| Feature | Details |
|---------|---------|
| Server pagination | Page size selector, page navigation |
| Search | Debounced server-side search |
| **Created On** | Formatted local date/time column |
| **Created By** | Resolved display name from API (`auditColumns`) |
| CSV export | Exports current page with correct values (see below) |
| Status chips | Color-coded document/record status |
| CRUD dialogs | Create, edit, delete where permitted |
| Workflow actions | Approve, complete, reject on operational documents |

**No global Refresh button** — data reloads automatically when search, page, or filters change.

### Inventory Log

- Dedicated page at `/inventory-log`
- Single page title (no duplicate headers)
- **Transaction type filter chips**: All, Goods Receipt, Transfer In/Out, Adjustment, Opening Stock, Manual Update
- Filter sends `transactionType` query param to API — only matching rows shown
- Color-coded type chips
- Created On / Created By audit columns

### CSV Export

`exportToCsv` utility exports grid data correctly:

- Status columns export label text (not `[object Object]`)
- Booleans → Active/Inactive, Yes/No, Low Stock/OK
- Dates → locale-formatted strings
- Amounts → localized numbers
- Transaction types → human-readable labels
- Optional per-column `exportValue` override on `GridColumn`

### User & Role Management

**Users**

- Create / edit / soft delete
- Activate, deactivate, lock, unlock toolbar actions
- Reset password dialog
- Assign multiple roles (checkbox list)
- Login history dialog
- CSV export

**Roles**

- Create / edit / delete / clone
- Enable / disable role
- Permission assignment via **checkbox grid** grouped by module
- Search + pagination

### Operational Workflows

| Module | Actions |
|--------|---------|
| Purchase Orders | Create, edit, approve, delete |
| Goods Receipts | Create, edit, complete (posts inventory), delete |
| Stock Transfers | Create, edit, approve, reject, complete, delete |
| Stock Adjustments | Create, edit, complete, delete |
| Inventory | View levels, manual create/update, delete |

### Reports

- Inventory valuation
- Low stock report
- Pending documents
- Monthly stock movement

---

## Project Structure

```
src/WarehouseHub.Web/
├── src/
│   ├── api/
│   │   └── client.ts           # Axios instance, auth interceptors
│   ├── components/
│   │   ├── ui/
│   │   │   ├── DataGridPanel.tsx    # Reusable paginated grid + export
│   │   │   ├── PageBackground.tsx   # Watermark background
│   │   │   ├── PageHeader.tsx
│   │   │   ├── StatCard.tsx
│   │   │   ├── SimpleBarChart.tsx
│   │   │   └── ChartComponents.tsx  # Pie, line charts
│   │   └── ProtectedRoute.tsx
│   ├── context/
│   │   ├── AuthContext.tsx     # Login, logout, permissions, token refresh
│   │   └── ThemeModeContext.tsx
│   ├── hooks/
│   │   └── usePagedList.ts     # Server pagination + search + extraQuery filters
│   ├── layout/
│   │   └── AppLayout.tsx       # Sidebar, header, search, notifications
│   ├── pages/                  # One page per route (22 pages)
│   ├── utils/
│   │   ├── exportCsv.ts        # CSV export with smart value formatting
│   │   └── gridColumns.ts      # Shared createdOn / createdBy columns
│   ├── validation/
│   │   └── schemas.ts          # Zod form schemas
│   ├── App.tsx                 # Route definitions
│   └── main.tsx
├── vite.config.ts              # Dev server port 5173, /api proxy
└── package.json
```

---

## API Integration

Vite proxies `/api` to the backend:

```ts
// vite.config.ts
server: {
  port: 5173,
  proxy: {
    '/api': { target: 'http://localhost:5027', changeOrigin: true },
  },
},
```

The Axios client attaches `Authorization: Bearer <token>` on every request. On 401 it attempts refresh via `/api/v1/auth/refresh` before redirecting to login.

### Pagination hook

`usePagedList(endpoint, search, pageSize, extraQuery)`:

- Calls `GET {endpoint}?pageNumber=&pageSize=&search=`
- Merges `extraQuery` (e.g. `transactionType=GoodsReceipt`) into params
- Resets to page 0 when search or filters change
- Cancels in-flight requests on unmount / re-fetch

### Audit columns

```ts
import { auditColumns } from '../utils/gridColumns';

const columns = [
  // ...module-specific columns
  ...auditColumns<MyRowType>(),
];
```

API returns `createdDate` (ISO string) and `createdBy` (resolved display name).

---

## Verify Everything Works

Run the backend first, then the frontend.

### 1. Install & build

```powershell
npm install
npm run build
```

Expected: TypeScript compile and Vite build succeed.

### 2. Login

1. Open http://localhost:5173/login
2. Login as `superadmin` / `SuperAdmin@123`
3. Expected: redirect to Dashboard with KPI cards populated

### 3. Dashboard charts

On `/`, confirm you see:

- KPI cards with non-zero numbers
- Bar / pie / line charts with data
- Pending actions section
- Recent movements table

### 4. List page audit columns

1. Go to **Categories** or **Products**
2. Confirm **Created On** and **Created By** columns appear
3. **Created By** should show names like `Super Admin`, not numeric IDs

### 5. CSV export

1. On **Users** or **Products**, click **Export CSV**
2. Open the downloaded file
3. Expected: status columns show `Active` / `Pending` etc., not `[object Object]`

### 6. Inventory log filter

1. Go to **Inventory Log**
2. Click **Goods Receipt** filter chip
3. Expected: only Goods Receipt rows; no Manual Update rows mixed in
4. Click **All** to reset

### 7. Permission-aware UI

1. Logout, login as `viewer` / `Viewer@123`
2. Expected: sidebar shows view-only modules; no Create/Edit/Delete buttons
3. Direct navigation to `/users` may show empty or restricted view

### 8. Theme & background

1. Toggle dark/light mode in header
2. Navigate to any page
3. Expected: subtle watermark visible behind content on all screens

### 9. Purchase order workflow

1. Login as `superadmin`
2. Go to **Purchase Orders** → create a PO
3. Approve it from the row actions
4. Expected: status chip updates; toast confirmation

### 10. Logout all devices

1. Profile menu → Logout all devices
2. Expected: redirect to login; previous tokens invalidated

---

## Environment Notes

| Setting | Default | Change in |
|---------|---------|-----------|
| Dev server port | 5173 | `vite.config.ts` |
| API proxy target | http://localhost:5027 | `vite.config.ts` |
| Brand name | StockPulse OMS | `src/config/brand.ts` |

For production, build static files with `npm run build` and serve the `dist/` folder behind a reverse proxy that forwards `/api` to the backend.

---

## Troubleshooting

| Issue | Solution |
|-------|----------|
| Blank page after login | Check browser console; ensure API is running on 5027 |
| Network error / CORS | Use `npm run dev` (Vite proxy), not opening `index.html` directly |
| 401 loop | Clear `localStorage`, login again |
| Empty grids | Login as `superadmin`; check API seed data ran |
| Filter not working on Inventory Log | Hard refresh; ensure `transactionType` appears in network tab query string |
| CSV shows wrong values | Ensure column uses `exportValue` for custom renderers |

---

## Related Documentation

- Backend API README: `../WarehouseHub.API/README.md`
- Root project overview: `../../README.md`
