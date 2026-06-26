import { Button, Dialog, DialogActions, DialogContent, DialogTitle, Stack, TextField } from '@mui/material';
import TuneOutlinedIcon from '@mui/icons-material/TuneOutlined';
import { useMemo, useState } from 'react';
import { apiClient } from '../api/client';
import { ConfirmDialog } from '../components/ui/ConfirmDialog';
import { DataGridPanel, type GridColumn } from '../components/ui/DataGridPanel';
import { DocumentLinesEditor, type AdjustmentLine } from '../components/ui/DocumentLinesEditor';
import { FormValidationAlert } from '../components/ui/FormValidationAlert';
import { SelectField } from '../components/ui/SelectField';
import { StatusChip } from '../components/ui/StatusChip';
import { WorkflowBanner } from '../components/ui/WorkflowBanner';
import { useAuth } from '../context/AuthContext';
import { useSnackbar } from '../context/SnackbarContext';
import { useMasterLookups } from '../hooks/useMasterLookups';
import { useZodForm } from '../hooks/useZodForm';
import { usePagedList } from '../hooks/usePagedList';
import type { StockAdjustmentItem } from '../types/management';
import { getApiErrorMessage } from '../utils/apiError';
import { exportToCsv } from '../utils/exportCsv';
import { auditColumns } from '../utils/gridColumns';
import { stockAdjustmentSchema, validateAdjustmentLines } from '../validation/schemas';

export function StockAdjustmentsPage() {
  const { showSuccess, showError } = useSnackbar();
  const { hasPermission } = useAuth();
  const { warehouses, products } = useMasterLookups();
  const [search, setSearch] = useState('');
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [open, setOpen] = useState(false);
  const [confirmOpen, setConfirmOpen] = useState(false);
  const [lines, setLines] = useState<AdjustmentLine[]>([]);
  const [lineError, setLineError] = useState<string | null>(null);
  const form = useZodForm(stockAdjustmentSchema, { warehousePublicId: '', reason: '' });
  const { items, error, loading, reload, page, setPage, pageSize, setPageSize, totalCount } = usePagedList<StockAdjustmentItem>('/stock-adjustments', search);

  const selected = useMemo(() => items.find((x) => x.publicId === selectedId) ?? null, [items, selectedId]);
  const isPending = selected?.status === 'Pending';

  const columns: GridColumn<StockAdjustmentItem>[] = [
    { id: 'adjustmentNumber', label: 'Adjustment #' },
    { id: 'warehouseName', label: 'Warehouse' },
    { id: 'reason', label: 'Reason' },
    { id: 'status', label: 'Status', render: (r) => <StatusChip label={r.status} /> },
    { id: 'adjustmentDate', label: 'Date', render: (r) => new Date(r.adjustmentDate).toLocaleDateString() },
    { id: 'lineCount', label: 'Lines', align: 'right' },
    ...auditColumns<StockAdjustmentItem>(),
  ];

  const openCreate = () => {
    form.reset({ warehousePublicId: '', reason: '' });
    setLines([]);
    setLineError(null);
    form.setSubmitted(false);
    setOpen(true);
  };

  const save = async () => {
    form.setSubmitted(true);
    const linesErr = validateAdjustmentLines(lines);
    setLineError(linesErr);
    if (!form.validate() || linesErr) return;
    try {
      await apiClient.post('/stock-adjustments', {
        warehousePublicId: form.values.warehousePublicId,
        reason: form.values.reason,
        lines,
      });
      showSuccess('Adjustment created — complete it to apply quantity changes.');
      setOpen(false);
      void reload();
    } catch (err) {
      showError(getApiErrorMessage(err));
    }
  };

  const complete = async () => {
    if (!selectedId) return;
    try {
      await apiClient.post(`/stock-adjustments/${selectedId}/complete`);
      showSuccess('Adjustment posted — inventory quantities updated.');
      void reload();
    } catch (err) {
      showError(getApiErrorMessage(err));
    }
  };

  const remove = async () => {
    if (!selectedId) return;
    try {
      await apiClient.delete(`/stock-adjustments/${selectedId}`);
      showSuccess('Adjustment cancelled.');
      setSelectedId(null);
      setConfirmOpen(false);
      void reload();
    } catch (err) {
      showError(getApiErrorMessage(err));
      setConfirmOpen(false);
    }
  };

  return (
    <>
      <WorkflowBanner
        title="Real-world flow: Stock adjustment"
        steps={[
          'During cycle count, physical qty differs from system — e.g. 48 tape rolls found vs 50 on hand.',
          'Create adjustment with reason and line changes: use negative qty for shrinkage/damage, positive for found stock.',
          'Supervisor completes adjustment to post the correction (cannot drive stock below zero).',
        ]}
      />
      <DataGridPanel
        title="Stock Adjustments"
        subtitle="Correct inventory after counts, damage, or write-offs"
        columns={columns}
        rows={items}
        loading={loading}
        error={error}
        search={search}
        onSearchChange={setSearch}
        selectedId={selectedId}
        onSelect={setSelectedId}
        onAdd={hasPermission('Inventory.Create') ? openCreate : undefined}
        onDelete={hasPermission('Inventory.Delete') && isPending ? () => setConfirmOpen(true) : undefined}
        onExport={() => exportToCsv('stock-adjustments', columns, items)}
        addLabel="Create Adjustment"
        page={page}
        pageSize={pageSize}
        totalCount={totalCount}
        onPageChange={setPage}
        onPageSizeChange={setPageSize}
        extraActions={
          selected && isPending && hasPermission('Inventory.Approve') ? (
            <Button variant="contained" color="success" startIcon={<TuneOutlinedIcon />} onClick={() => void complete()}>
              Complete Adjustment
            </Button>
          ) : undefined
        }
      />
      <Dialog open={open} onClose={() => setOpen(false)} fullWidth maxWidth="md">
        <DialogTitle>Create Stock Adjustment</DialogTitle>
        <DialogContent>
          <Stack spacing={2} sx={{ mt: 1 }}>
            <FormValidationAlert show={form.submitted && (Object.keys(form.errors).length > 0 || Boolean(lineError))} />
            <SelectField label="Warehouse" required value={form.values.warehousePublicId}
              onChange={(v) => form.setField('warehousePublicId', v)}
              options={warehouses.map((w) => ({ value: w.publicId, label: w.name }))}
              error={form.hasError('warehousePublicId')} helperText={form.fieldError('warehousePublicId')} />
            <TextField label="Reason" required value={form.values.reason}
              onChange={(e) => form.setField('reason', e.target.value)}
              placeholder="e.g. Cycle count variance, damaged goods, found stock"
              error={form.hasError('reason')} helperText={form.fieldError('reason')} />
            <DocumentLinesEditor mode="adjustment" products={products} adjustmentLines={lines} onAdjustmentChange={setLines} lineError={lineError} />
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setOpen(false)}>Cancel</Button>
          <Button variant="contained" onClick={() => void save()}>Create Adjustment</Button>
        </DialogActions>
      </Dialog>
      <ConfirmDialog open={confirmOpen} title="Cancel Adjustment" message="Delete this pending adjustment?" onCancel={() => setConfirmOpen(false)} onConfirm={() => void remove()} />
    </>
  );
}
