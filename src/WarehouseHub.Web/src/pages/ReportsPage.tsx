import { Alert, Box, Paper, Table, TableBody, TableCell, TableHead, TableRow, Typography } from '@mui/material';
import { useEffect, useState } from 'react';
import { messages } from '../config/messages';
import { apiClient, type ApiResponse } from '../api/client';

type ValuationItem = { warehouse: string; product: string; sku: string; quantityOnHand: number; unitPrice: number; value: number };
type LowStockItem = { warehouse: string; product: string; sku: string; quantityOnHand: number; reorderLevel: number; shortage: number };
type MovementItem = { year: number; month: number; inbound: number; outbound: number };

export function ReportsPage() {
  const [valuation, setValuation] = useState<ValuationItem[]>([]);
  const [totalValue, setTotalValue] = useState(0);
  const [lowStock, setLowStock] = useState<LowStockItem[]>([]);
  const [movement, setMovement] = useState<MovementItem[]>([]);
  const [error, setError] = useState('');

  useEffect(() => {
    void Promise.all([
      apiClient.get<ApiResponse<{ items: ValuationItem[]; totalValue: number }>>('/reports/inventory-valuation'),
      apiClient.get<ApiResponse<LowStockItem[]>>('/reports/low-stock'),
      apiClient.get<ApiResponse<MovementItem[]>>('/reports/monthly-stock-movement'),
    ])
      .then(([v, l, m]) => {
        setValuation(v.data.data.items);
        setTotalValue(v.data.data.totalValue);
        setLowStock(l.data.data);
        setMovement(m.data.data);
      })
      .catch(() => setError(messages.loadFailed.reports));
  }, []);

  return (
    <Box>
      <Typography variant="h5" sx={{ mb: 2 }}>Reports</Typography>
      {error && <Alert severity="warning" sx={{ mb: 2 }}>{error}</Alert>}

      <Paper sx={{ p: 2, mb: 2 }}>
        <Typography variant="h6">Inventory Valuation — Total: {totalValue.toLocaleString()}</Typography>
        <Table size="small">
          <TableHead><TableRow><TableCell>Warehouse</TableCell><TableCell>Product</TableCell><TableCell>SKU</TableCell><TableCell align="right">Qty</TableCell><TableCell align="right">Value</TableCell></TableRow></TableHead>
          <TableBody>
            {valuation.map((x) => (
              <TableRow key={`${x.warehouse}-${x.sku}`}>
                <TableCell>{x.warehouse}</TableCell><TableCell>{x.product}</TableCell><TableCell>{x.sku}</TableCell>
                <TableCell align="right">{x.quantityOnHand}</TableCell><TableCell align="right">{x.value.toLocaleString()}</TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </Paper>

      <Paper sx={{ p: 2, mb: 2 }}>
        <Typography variant="h6" sx={{ mb: 1 }}>Low Stock Report</Typography>
        <Table size="small">
          <TableHead><TableRow><TableCell>Warehouse</TableCell><TableCell>Product</TableCell><TableCell align="right">On Hand</TableCell><TableCell align="right">Reorder</TableCell><TableCell align="right">Shortage</TableCell></TableRow></TableHead>
          <TableBody>
            {lowStock.map((x) => (
              <TableRow key={`${x.warehouse}-${x.sku}`}>
                <TableCell>{x.warehouse}</TableCell><TableCell>{x.product}</TableCell>
                <TableCell align="right">{x.quantityOnHand}</TableCell><TableCell align="right">{x.reorderLevel}</TableCell><TableCell align="right">{x.shortage}</TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </Paper>

      <Paper sx={{ p: 2 }}>
        <Typography variant="h6" sx={{ mb: 1 }}>Monthly Stock Movement</Typography>
        <Table size="small">
          <TableHead><TableRow><TableCell>Month</TableCell><TableCell align="right">Inbound (GR)</TableCell><TableCell align="right">Outbound (Transfers)</TableCell></TableRow></TableHead>
          <TableBody>
            {movement.map((x) => (
              <TableRow key={`${x.year}-${x.month}`}>
                <TableCell>{x.month}/{x.year}</TableCell>
                <TableCell align="right">{x.inbound}</TableCell><TableCell align="right">{x.outbound}</TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </Paper>
    </Box>
  );
}
