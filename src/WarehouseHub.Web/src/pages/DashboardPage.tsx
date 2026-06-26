import WarehouseOutlinedIcon from '@mui/icons-material/WarehouseOutlined';
import Inventory2OutlinedIcon from '@mui/icons-material/Inventory2Outlined';
import StorefrontOutlinedIcon from '@mui/icons-material/StorefrontOutlined';
import WarningAmberOutlinedIcon from '@mui/icons-material/WarningAmberOutlined';
import SwapHorizOutlinedIcon from '@mui/icons-material/SwapHorizOutlined';
import ShoppingCartOutlinedIcon from '@mui/icons-material/ShoppingCartOutlined';
import LocalShippingOutlinedIcon from '@mui/icons-material/LocalShippingOutlined';
import TuneOutlinedIcon from '@mui/icons-material/TuneOutlined';
import HistoryOutlinedIcon from '@mui/icons-material/HistoryOutlined';
import {
  Alert,
  Box,
  Divider,
  Paper,
  Stack,
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableRow,
  Typography,
} from '@mui/material';
import { useEffect, useState, type ReactNode } from 'react';
import { apiClient, type ApiResponse } from '../api/client';
import { GroupedStatusChart, SimpleBarChart } from '../components/ui/SimpleBarChart';
import { LineChart, PieChart } from '../components/ui/ChartComponents';
import { PageHeader } from '../components/ui/PageHeader';
import { StatCard } from '../components/ui/StatCard';
import { messages } from '../config/messages';

type Summary = {
  products: number;
  warehouses: number;
  suppliers: number;
  inventoryValue: number;
  lowStock: number;
  highStock: number;
  normalStock: number;
  pendingTransfers: number;
  pendingPurchases: number;
  pendingReceipts: number;
  pendingAdjustments: number;
  movementsToday: number;
};

type CategoryQty = { category: string; quantity: number };
type WarehouseQty = { warehouse: string; quantity: number };
type StockHealth = { label: string; count: number };
type MonthlyPurchase = { year: number; month: number; totalAmount: number };
type MonthlyMovement = { year: number; month: number; movementCount: number };
type Pipeline = { document: string; pending: number; approved: number; completed: number };
type RecentMove = {
  referenceNumber: string;
  transactionType: string;
  warehouseName: string;
  productSku: string;
  quantityChange: number;
  quantityAfter: number;
  createdDate: string;
};

function SectionTitle({ children }: { children: string }) {
  return (
    <Typography
      variant="overline"
      sx={{ display: 'block', letterSpacing: 1.2, fontWeight: 700, color: 'text.secondary', mb: 1.5 }}
    >
      {children}
    </Typography>
  );
}

function PendingRow({
  icon,
  label,
  count,
  accent,
}: {
  icon: ReactNode;
  label: string;
  count: number;
  accent: string;
}) {
  return (
    <Stack direction="row" sx={{ py: 1.25, alignItems: 'center', justifyContent: 'space-between' }}>
      <Stack direction="row" spacing={1.5} sx={{ alignItems: 'center' }}>
        <Box
          sx={{
            width: 36,
            height: 36,
            borderRadius: 1.5,
            display: 'grid',
            placeItems: 'center',
            bgcolor: `${accent}18`,
            color: accent,
          }}
        >
          {icon}
        </Box>
        <Typography variant="body2" sx={{ fontWeight: 500 }}>{label}</Typography>
      </Stack>
      <Typography variant="h6" sx={{ fontWeight: 800, color: count > 0 ? accent : 'text.secondary' }}>
        {count}
      </Typography>
    </Stack>
  );
}

export function DashboardPage() {
  const [summary, setSummary] = useState<Summary | null>(null);
  const [categories, setCategories] = useState<CategoryQty[]>([]);
  const [warehouses, setWarehouses] = useState<WarehouseQty[]>([]);
  const [stockHealth, setStockHealth] = useState<StockHealth[]>([]);
  const [purchases, setPurchases] = useState<MonthlyPurchase[]>([]);
  const [movements, setMovements] = useState<MonthlyMovement[]>([]);
  const [pipeline, setPipeline] = useState<Pipeline[]>([]);
  const [recent, setRecent] = useState<RecentMove[]>([]);
  const [error, setError] = useState('');

  useEffect(() => {
    void Promise.all([
      apiClient.get<ApiResponse<Summary>>('/dashboard/summary'),
      apiClient.get<ApiResponse<CategoryQty[]>>('/dashboard/inventory-by-category'),
      apiClient.get<ApiResponse<WarehouseQty[]>>('/dashboard/inventory-by-warehouse'),
      apiClient.get<ApiResponse<StockHealth[]>>('/dashboard/stock-health'),
      apiClient.get<ApiResponse<MonthlyPurchase[]>>('/dashboard/monthly-purchases'),
      apiClient.get<ApiResponse<MonthlyMovement[]>>('/dashboard/monthly-stock-movement'),
      apiClient.get<ApiResponse<Pipeline[]>>('/dashboard/document-pipeline'),
      apiClient.get<ApiResponse<RecentMove[]>>('/dashboard/recent-movements'),
    ])
      .then(([s, c, w, h, p, m, pipe, rec]) => {
        setSummary(s.data.data);
        setCategories(c.data.data);
        setWarehouses(w.data.data);
        setStockHealth(h.data.data);
        setPurchases(p.data.data);
        setMovements(m.data.data);
        setPipeline(pipe.data.data);
        setRecent(rec.data.data);
      })
      .catch(() => setError(messages.loadFailed.dashboard));
  }, []);

  const today = new Date().toLocaleDateString(undefined, {
    weekday: 'long',
    year: 'numeric',
    month: 'long',
    day: 'numeric',
  });

  return (
    <Box>
      <PageHeader
        title="Dashboard"
        subtitle="Stock levels, procurement pipeline, and today's activity at a glance"
        breadcrumb="Dashboard"
      />

      {error && <Alert severity="warning" sx={{ mb: 2 }}>{error}</Alert>}

      <Paper
        elevation={0}
        sx={{
          mb: 3,
          p: 2.5,
          borderLeft: 4,
          borderColor: 'primary.main',
          background: (t) => t.palette.mode === 'dark'
            ? 'linear-gradient(90deg, rgba(13,148,136,0.12), transparent)'
            : 'linear-gradient(90deg, rgba(13,148,136,0.08), #ffffff)',
        }}
      >
        <Typography variant="h6" sx={{ fontWeight: 700 }} gutterBottom>
          Welcome back
        </Typography>
        <Typography variant="body2" color="text.secondary">{today}</Typography>
      </Paper>

      {summary && (
        <>
          <SectionTitle>Key metrics</SectionTitle>
          <Box
            sx={{
              display: 'grid',
              gap: 2,
              gridTemplateColumns: { xs: '1fr', sm: '1fr 1fr', lg: 'repeat(4, 1fr)' },
              mb: 3,
            }}
          >
            <StatCard
              title="Inventory Value (₹)"
              value={summary.inventoryValue.toLocaleString()}
              icon={<Inventory2OutlinedIcon />}
              accent="#0d9488"
            />
            <StatCard title="Products" value={summary.products} icon={<Inventory2OutlinedIcon />} accent="#0891b2" />
            <StatCard title="Warehouses" value={summary.warehouses} icon={<WarehouseOutlinedIcon />} accent="#0f766e" />
            <StatCard title="Movements Today" value={summary.movementsToday} icon={<HistoryOutlinedIcon />} accent="#7c3aed" />
          </Box>

          <Box
            sx={{
              display: 'grid',
              gap: 2,
              gridTemplateColumns: { xs: '1fr', lg: '1fr 1fr' },
              mb: 3,
            }}
          >
            <Paper sx={{ p: 2.5 }}>
              <SectionTitle>Stock health</SectionTitle>
              <PieChart
                title=""
                variant="donut"
                items={stockHealth.map((x) => ({
                  label: x.label,
                  value: x.count,
                  color: x.label === 'Low Stock' ? '#dc2626' : x.label === 'High Stock' ? '#d97706' : '#059669',
                }))}
              />
              <Stack direction="row" spacing={2} sx={{ mt: 1, justifyContent: 'center' }}>
                <Typography variant="caption" color="error.main">Low: {summary.lowStock}</Typography>
                <Typography variant="caption" color="success.main">Normal: {summary.normalStock}</Typography>
                <Typography variant="caption" sx={{ color: '#d97706' }}>High: {summary.highStock}</Typography>
              </Stack>
            </Paper>

            <Paper sx={{ p: 2.5 }}>
              <SectionTitle>Pending actions</SectionTitle>
              <Typography variant="body2" color="text.secondary" sx={{ mb: 1 }}>
                Documents awaiting your attention
              </Typography>
              <Divider sx={{ mb: 0.5 }} />
              <PendingRow icon={<ShoppingCartOutlinedIcon fontSize="small" />} label="Purchase orders" count={summary.pendingPurchases} accent="#ea580c" />
              <Divider />
              <PendingRow icon={<LocalShippingOutlinedIcon fontSize="small" />} label="Goods receipts" count={summary.pendingReceipts} accent="#2563eb" />
              <Divider />
              <PendingRow icon={<SwapHorizOutlinedIcon fontSize="small" />} label="Stock transfers" count={summary.pendingTransfers} accent="#9333ea" />
              <Divider />
              <PendingRow icon={<TuneOutlinedIcon fontSize="small" />} label="Stock adjustments" count={summary.pendingAdjustments} accent="#b45309" />
              <Divider sx={{ mt: 1 }} />
              <Stack direction="row" sx={{ pt: 1, alignItems: 'center', justifyContent: 'space-between' }}>
                <Stack direction="row" spacing={1} sx={{ alignItems: 'center' }}>
                  <WarningAmberOutlinedIcon fontSize="small" color="error" />
                  <Typography variant="body2">Low-stock SKUs</Typography>
                </Stack>
                <Typography variant="body1" sx={{ fontWeight: 800, color: summary.lowStock > 0 ? 'error.main' : 'text.secondary' }}>
                  {summary.lowStock}
                </Typography>
              </Stack>
              <Stack direction="row" sx={{ pt: 1, alignItems: 'center', justifyContent: 'space-between' }}>
                <Stack direction="row" spacing={1} sx={{ alignItems: 'center' }}>
                  <StorefrontOutlinedIcon fontSize="small" color="action" />
                  <Typography variant="body2">Active suppliers</Typography>
                </Stack>
                <Typography variant="body1" sx={{ fontWeight: 800 }}>{summary.suppliers}</Typography>
              </Stack>
            </Paper>
          </Box>
        </>
      )}

      <SectionTitle>Trends & distribution</SectionTitle>
      <Box
        sx={{
          display: 'grid',
          gap: 2,
          gridTemplateColumns: { xs: '1fr', md: '1fr 1fr' },
          mb: 3,
        }}
      >
        <Paper sx={{ p: 2.5 }}>
          <LineChart
            title="Monthly Purchases (₹)"
            color="#0d9488"
            points={purchases.map((x) => ({ label: `${x.month}/${x.year}`, value: x.totalAmount }))}
          />
        </Paper>
        <Paper sx={{ p: 2.5 }}>
          <LineChart
            title="Monthly Stock Movements"
            color="#059669"
            points={movements.map((x) => ({ label: `${x.month}/${x.year}`, value: x.movementCount }))}
          />
        </Paper>
        <Paper sx={{ p: 2.5 }}>
          <SimpleBarChart
            title="Inventory by Warehouse"
            color="#0891b2"
            items={warehouses.map((x) => ({ label: x.warehouse, value: x.quantity }))}
          />
        </Paper>
        <Paper sx={{ p: 2.5 }}>
          <PieChart
            title="Inventory by Category"
            variant="pie"
            items={categories.map((x, i) => ({
              label: x.category,
              value: x.quantity,
              color: ['#0d9488', '#7c3aed', '#0891b2', '#d97706'][i % 4],
            }))}
          />
        </Paper>
      </Box>

      <SectionTitle>Operations</SectionTitle>
      <Box
        sx={{
          display: 'grid',
          gap: 2,
          gridTemplateColumns: { xs: '1fr', lg: '3fr 2fr' },
        }}
      >
        <Paper sx={{ p: 2.5 }}>
          <GroupedStatusChart
            title="Document Pipeline"
            groups={pipeline.map((p) => ({
              label: p.document,
              pending: p.pending,
              approved: p.approved,
              completed: p.completed,
            }))}
          />
        </Paper>
        <Paper sx={{ p: 2.5 }}>
          <Typography variant="subtitle1" sx={{ mb: 2, fontWeight: 700 }}>
            Recent Movements
          </Typography>
          <Table size="small">
            <TableHead>
              <TableRow>
                <TableCell>Ref</TableCell>
                <TableCell>Type</TableCell>
                <TableCell align="right">Qty</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {recent.length === 0 ? (
                <TableRow>
                  <TableCell colSpan={3}>
                    <Typography color="text.secondary">{messages.empty.movements}</Typography>
                  </TableCell>
                </TableRow>
              ) : (
                recent.map((r) => (
                  <TableRow key={`${r.referenceNumber}-${r.createdDate}`}>
                    <TableCell sx={{ fontSize: '0.8rem' }}>{r.referenceNumber}</TableCell>
                    <TableCell sx={{ fontSize: '0.8rem' }}>{r.transactionType}</TableCell>
                    <TableCell
                      align="right"
                      sx={{
                        fontSize: '0.8rem',
                        fontWeight: 700,
                        color: r.quantityChange >= 0 ? 'success.main' : 'error.main',
                      }}
                    >
                      {r.quantityChange >= 0 ? `+${r.quantityChange}` : r.quantityChange}
                    </TableCell>
                  </TableRow>
                ))
              )}
            </TableBody>
          </Table>
        </Paper>
      </Box>
    </Box>
  );
}
