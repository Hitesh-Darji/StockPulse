import { Box, Chip, Paper, Stack, Typography } from '@mui/material';
import { useMemo, useState } from 'react';
import { DataGridPanel, type GridColumn } from '../components/ui/DataGridPanel';
import { PageHeader } from '../components/ui/PageHeader';
import { usePagedList } from '../hooks/usePagedList';
import { auditColumns } from '../utils/gridColumns';

type InventoryLogItem = {
  publicId: string;
  warehouseName: string;
  productName: string;
  productSku: string;
  quantityChange: number;
  quantityAfter: number;
  transactionType: string;
  referenceType: string;
  referenceNumber: string;
  notes?: string;
  createdBy: string;
  createdDate: string;
};

const TYPE_FILTERS = ['All', 'GoodsReceipt', 'TransferIn', 'TransferOut', 'Adjustment', 'OpeningStock', 'ManualUpdate'] as const;

const typeColors: Record<string, 'default' | 'primary' | 'success' | 'warning' | 'error' | 'info'> = {
  GoodsReceipt: 'success',
  TransferIn: 'info',
  TransferOut: 'warning',
  Adjustment: 'error',
  OpeningStock: 'default',
  ManualUpdate: 'primary',
};

export function InventoryLogPage() {
  const [search, setSearch] = useState('');
  const [typeFilter, setTypeFilter] = useState<string>('All');
  const [selectedId, setSelectedId] = useState<string | null>(null);

  const typeQuery = useMemo(() => {
    if (typeFilter === 'All') return '';
    const params = new URLSearchParams({ transactionType: typeFilter });
    return params.toString();
  }, [typeFilter]);

  const { items, error, loading, page, setPage, pageSize, setPageSize, totalCount } =
    usePagedList<InventoryLogItem>('/inventory-transactions', search, 25, typeQuery);

  const columns: GridColumn<InventoryLogItem>[] = [
    {
      id: 'transactionType',
      label: 'Type',
      render: (r) => (
        <Chip
          size="small"
          label={r.transactionType.replace(/([A-Z])/g, ' $1').trim()}
          color={typeColors[r.transactionType] ?? 'default'}
          variant="outlined"
        />
      ),
    },
    { id: 'referenceType', label: 'Source', render: (r) => r.referenceType },
    { id: 'warehouseName', label: 'Warehouse' },
    { id: 'productSku', label: 'SKU' },
    { id: 'productName', label: 'Product' },
    {
      id: 'quantityChange',
      label: 'Qty Change',
      align: 'right',
      render: (r) => (
        <Typography component="span" sx={{ fontWeight: 700, color: r.quantityChange >= 0 ? 'success.main' : 'error.main' }}>
          {r.quantityChange >= 0 ? `+${r.quantityChange}` : r.quantityChange}
        </Typography>
      ),
    },
    { id: 'quantityAfter', label: 'After', align: 'right' },
    { id: 'referenceNumber', label: 'Reference' },
    { id: 'notes', label: 'Notes' },
    ...auditColumns<InventoryLogItem>(),
  ];

  return (
    <Box>
      <PageHeader
        title="Inventory Log"
        subtitle="Audit trail of receipts, transfers, adjustments, opening stock, and manual updates"
        breadcrumb="Inventory Log"
      />

      <Paper sx={{ p: 2, mb: 2 }}>
        <Typography variant="body2" color="text.secondary" sx={{ mb: 1.5 }}>
          Filter by movement type — adjustments appear here when a stock adjustment is completed.
        </Typography>
        <Stack direction="row" spacing={1} useFlexGap sx={{ flexWrap: 'wrap' }}>
          {TYPE_FILTERS.map((t) => (
            <Chip
              key={t}
              label={t === 'All' ? 'All types' : t.replace(/([A-Z])/g, ' $1').trim()}
              clickable
              color={typeFilter === t ? 'primary' : 'default'}
              variant={typeFilter === t ? 'filled' : 'outlined'}
              onClick={() => {
                setTypeFilter(t);
                setPage(0);
              }}
            />
          ))}
        </Stack>
      </Paper>

      <DataGridPanel
        hideHeader
        title="Inventory Log"
        columns={columns}
        rows={items}
        loading={loading}
        error={error}
        search={search}
        onSearchChange={setSearch}
        selectedId={selectedId}
        onSelect={setSelectedId}
        page={page}
        pageSize={pageSize}
        totalCount={totalCount}
        onPageChange={setPage}
        onPageSizeChange={setPageSize}
      />
    </Box>
  );
}
