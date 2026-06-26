import type { ReactNode } from 'react';
import { Navigate, Route, Routes } from 'react-router-dom';
import { ProtectedRoute } from './components/ProtectedRoute';
import { AppLayout } from './layout/AppLayout';
import { AuditLogsPage } from './pages/AuditLogsPage';
import { CategoriesPage } from './pages/CategoriesPage';
import { DashboardPage } from './pages/DashboardPage';
import { GoodsReceiptsPage } from './pages/GoodsReceiptsPage';
import { InventoryLogPage } from './pages/InventoryLogPage';
import { InventoryPage } from './pages/InventoryPage';
import { ForgotPasswordPage } from './pages/ForgotPasswordPage';
import { LoginPage } from './pages/LoginPage';
import { ResetPasswordPage } from './pages/ResetPasswordPage';
import { NotificationsPage } from './pages/NotificationsPage';
import { PermissionsPage } from './pages/PermissionsPage';
import { ProductsPage } from './pages/ProductsPage';
import { ProfilePage } from './pages/ProfilePage';
import { PurchaseOrdersPage } from './pages/PurchaseOrdersPage';
import { ReportsPage } from './pages/ReportsPage';
import { RolesPage } from './pages/RolesPage';
import { SettingsPage } from './pages/SettingsPage';
import { StockAdjustmentsPage } from './pages/StockAdjustmentsPage';
import { StockTransfersPage } from './pages/StockTransfersPage';
import { SuppliersPage } from './pages/SuppliersPage';
import { UsersPage } from './pages/UsersPage';
import { WarehousesPage } from './pages/WarehousesPage';

function withLayout(page: ReactNode) {
  return (
    <ProtectedRoute>
      <AppLayout>{page}</AppLayout>
    </ProtectedRoute>
  );
}

function App() {
  return (
    <Routes>
      <Route path="/login" element={<LoginPage />} />
      <Route path="/forgot-password" element={<ForgotPasswordPage />} />
      <Route path="/reset-password" element={<ResetPasswordPage />} />
      <Route path="/" element={withLayout(<DashboardPage />)} />
      <Route path="/warehouses" element={withLayout(<WarehousesPage />)} />
      <Route path="/categories" element={withLayout(<CategoriesPage />)} />
      <Route path="/suppliers" element={withLayout(<SuppliersPage />)} />
      <Route path="/products" element={withLayout(<ProductsPage />)} />
      <Route path="/inventory" element={withLayout(<InventoryPage />)} />
      <Route path="/inventory-log" element={withLayout(<InventoryLogPage />)} />
      <Route path="/purchase-orders" element={withLayout(<PurchaseOrdersPage />)} />
      <Route path="/goods-receipts" element={withLayout(<GoodsReceiptsPage />)} />
      <Route path="/stock-transfers" element={withLayout(<StockTransfersPage />)} />
      <Route path="/stock-adjustments" element={withLayout(<StockAdjustmentsPage />)} />
      <Route path="/reports" element={withLayout(<ReportsPage />)} />
      <Route path="/notifications" element={withLayout(<NotificationsPage />)} />
      <Route path="/audit-logs" element={withLayout(<AuditLogsPage />)} />
      <Route path="/settings" element={withLayout(<SettingsPage />)} />
      <Route path="/profile" element={withLayout(<ProfilePage />)} />
      <Route path="/users" element={withLayout(<UsersPage />)} />
      <Route path="/roles" element={withLayout(<RolesPage />)} />
      <Route path="/permissions" element={withLayout(<PermissionsPage />)} />
      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  );
}

export default App;
