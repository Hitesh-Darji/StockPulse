# WarehouseHub — Frontend Documentation

React 19 + TypeScript SPA for **StockPulse OMS / WarehouseHub**. MUI components, JWT auth, permission-aware UI, paginated grids, dashboard charts, CSV export.

**Source code:** `src/WarehouseHub.Web/`

---

## Tech Stack

| Area | Technology |
|------|------------|
| UI | React 19 + TypeScript |
| Build | Vite 8 |
| Components | MUI (Material UI) 9 |
| Routing | React Router 7 |
| HTTP | Axios |
| Forms | React Hook Form + Zod |

---

## Prerequisites

- Node.js 20+
- Backend API running at **http://localhost:5027** (see [BACKEND.md](./BACKEND.md))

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
| `/api/*` | Proxied to `http://localhost:5027` |

```powershell
npm run build    # Production build
npm run preview  # Preview build
npm run lint     # oxlint
```

---

## Demo Login

| Username | Password | Use for |
|----------|----------|---------|
| superadmin | SuperAdmin@123 | Full access |
| admin | Admin@123 | Admin workflows |
| whmanager | Manager@123 | Warehouse & inventory |
| viewer | Viewer@123 | Read-only UI |

---

## Routes

| Path | Page |
|------|------|
| `/login` | Login |
| `/forgot-password` | Forgot password |
| `/reset-password` | Reset password |
| `/` | Dashboard |
| `/warehouses` | Warehouses |
| `/categories` | Categories |
| `/suppliers` | Suppliers |
| `/products` | Products |
| `/inventory` | Inventory levels |
| `/inventory-log` | Stock movement history |
| `/purchase-orders` | Purchase orders |
| `/goods-receipts` | Goods receipts |
| `/stock-transfers` | Stock transfers |
| `/stock-adjustments` | Stock adjustments |
| `/reports` | Reports |
| `/notifications` | Notifications |
| `/audit-logs` | Audit logs |
| `/settings` | Settings |
| `/profile` | Profile |
| `/users` | Users |
| `/roles` | Roles |
| `/permissions` | Permissions |

Menu items and buttons are hidden when the user lacks the required permission.

---

## Features

### Authentication & Session

- Login with Remember Me
- Auto token refresh on 401
- Logout and **Logout all devices**
- Forgot / reset password
- Profile edit and change password

### Layout & UX

- Collapsible sidebar (grouped by module)
- Light / dark theme toggle
- Page background watermark on all screens
- Global header search
- Notification bell with unread badge
- Toast feedback and delete confirmations

### Dashboard

1. Welcome banner
2. 4 KPI cards (products, warehouses, suppliers, inventory value)
3. Stock health (low / normal / high)
4. Pending actions (transfers, POs, receipts, adjustments)
5. Charts (category, warehouse, pie, line)
6. Document pipeline
7. Recent movements table

### List Pages

Every list includes:

- Server pagination and search
- **Created On** and **Created By** columns
- CSV export (correct status labels, not `[object Object]`)
- Status chips and CRUD dialogs
- Workflow actions (approve, complete, reject)

Data reloads automatically — no global Refresh button.

### Inventory Log

- Filter chips: All, Goods Receipt, Transfer In/Out, Adjustment, Opening Stock, Manual Update
- Sends `transactionType` to API
- Single page title (no duplicate headers)

### User & Role Management

- **Users:** CRUD, activate/deactivate, lock/unlock, reset password, roles, login history, CSV export
- **Roles:** CRUD, clone, permission checkbox grid by module

### Operational Workflows

| Module | Actions |
|--------|---------|
| Purchase Orders | Create, edit, approve, delete |
| Goods Receipts | Create, edit, complete, delete |
| Stock Transfers | Create, edit, approve, reject, complete |
| Stock Adjustments | Create, edit, complete, delete |
| Inventory | View, manual update, delete |

---

## Project Structure

```
src/WarehouseHub.Web/
├── src/
│   ├── api/client.ts              # Axios + auth interceptors
│   ├── components/ui/             # DataGridPanel, PageBackground, charts
│   ├── context/                   # AuthContext, ThemeModeContext
│   ├── hooks/usePagedList.ts      # Pagination + filters
│   ├── layout/AppLayout.tsx       # Sidebar, header, search
│   ├── pages/                     # 22 route pages
│   ├── utils/
│   │   ├── exportCsv.ts           # CSV export
│   │   └── gridColumns.ts         # Audit columns
│   └── validation/schemas.ts      # Zod schemas
├── vite.config.ts                 # Port 5173, /api proxy
└── package.json
```

---

## Key Utilities

### Pagination hook

```ts
usePagedList(endpoint, search, pageSize, extraQuery)
```

- Merges `extraQuery` (e.g. `transactionType=GoodsReceipt`)
- Resets page on search/filter change
- Cancels in-flight requests

### Audit columns

```ts
import { auditColumns } from '../utils/gridColumns';
// ...auditColumns<MyRowType>()
```

---

## Verify Frontend Works

1. **Build:** `npm run build` — should succeed
2. **Login:** http://localhost:5173/login as `superadmin` / `SuperAdmin@123`
3. **Dashboard:** KPI cards and charts show data
4. **Audit columns:** Categories/Products show Created On / Created By (e.g. `Super Admin`)
5. **CSV export:** Export from Users — status shows `Active`, not `[object Object]`
6. **Inventory log:** Filter by Goods Receipt — only matching rows
7. **Permissions:** Login as `viewer` — no create/edit/delete buttons
8. **Theme:** Toggle dark/light — watermark visible on all pages
9. **PO workflow:** Create and approve a purchase order
10. **Logout all:** Profile menu → invalidates all sessions

---

## Configuration

| Setting | Default | File |
|---------|---------|------|
| Dev port | 5173 | `vite.config.ts` |
| API proxy | http://localhost:5027 | `vite.config.ts` |
| Brand name | StockPulse OMS | `src/config/brand.ts` |

Production: `npm run build` → serve `dist/` with reverse proxy for `/api`.

---

## Troubleshooting

| Issue | Solution |
|-------|----------|
| Blank page after login | Check console; ensure API on 5027 |
| CORS / network error | Use `npm run dev`, not file:// |
| 401 loop | Clear `localStorage`, re-login |
| Empty grids | Login as `superadmin`; check API seed |
| Filter not working | Check `transactionType` in network tab |

---

## See Also

- [BACKEND.md](./BACKEND.md) — API documentation
- [README.md](./README.md) — Project overview
