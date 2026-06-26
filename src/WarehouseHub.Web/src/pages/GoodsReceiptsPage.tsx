import { Button, Dialog, DialogActions, DialogContent, DialogTitle, MenuItem, Stack, TextField } from '@mui/material';
import LocalShippingOutlinedIcon from '@mui/icons-material/LocalShippingOutlined';
import { useEffect, useMemo, useState } from 'react';
import { apiClient } from '../api/client';
import { ConfirmDialog } from '../components/ui/ConfirmDialog';
import { DataGridPanel, type GridColumn } from '../components/ui/DataGridPanel';
import { DocumentLinesEditor, type GrLine } from '../components/ui/DocumentLinesEditor';
import { FormValidationAlert } from '../components/ui/FormValidationAlert';
import { SelectField } from '../components/ui/SelectField';
import { StatusChip } from '../components/ui/StatusChip';
import { WorkflowBanner } from '../components/ui/WorkflowBanner';
import { useAuth } from '../context/AuthContext';
import { useSnackbar } from '../context/SnackbarContext';
import { useMasterLookups } from '../hooks/useMasterLookups';
import { useZodForm } from '../hooks/useZodForm';
import { usePagedList } from '../hooks/usePagedList';
import type { GoodsReceiptItem, PurchaseOrderItem } from '../types/management';
import { getApiErrorMessage } from '../utils/apiError';
import { exportToCsv } from '../utils/exportCsv';
import { auditColumns } from '../utils/gridColumns';
import { goodsReceiptSchema, validateReceiptLines } from '../validation/schemas';

export function GoodsReceiptsPage() {
  const { showSuccess, showError } = useSnackbar();
  const { hasPermission } = useAuth();
  const { warehouses, products } = useMasterLookups();
  const [search, setSearch] = useState('');
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [open, setOpen] = useState(false);
  const [confirmOpen, setConfirmOpen] = useState(false);
  const [purchaseOrders, setPurchaseOrders] = useState<PurchaseOrderItem[]>([]);
  const [poPublicId, setPoPublicId] = useState('');
  const [lines, setLines] = useState<GrLine[]>([]);
  const [lineError, setLineError] = useState<string | null>(null);
  const form = useZodForm(goodsReceiptSchema, { warehousePublicId: '', purchaseOrderPublicId: '' });
  const { items, error, loading, reload, page, setPage, pageSize, setPageSize, totalCount } = usePagedList<GoodsReceiptItem>('/goods-receipts', search);

  const selected = useMemo(() => items.find((x) => x.publicId === selectedId) ?? null, [items, selectedId]);
  const isPending = selected?.status === 'Pending';

  useEffect(() => {
    void apiClient.get('/purchase-orders?pageNumber=1&pageSize=100')
      .then((r) => setPurchaseOrders(r.data.data.items.filter((po: PurchaseOrderItem) => po.status === 'Approved' || po.status === 'Pending')));
  }, []);

  const columns: GridColumn<GoodsReceiptItem>[] = [
    { id: 'receiptNumber', label: 'Receipt #' },
    { id: 'warehouseName', label: 'Warehouse' },
    { id: 'status', label: 'Status', render: (r) => <StatusChip label={r.status} /> },
    { id: 'receivedDate', label: 'Date', render: (r) => new Date(r.receivedDate).toLocaleDateString() },
    { id: 'lineCount', label: 'Lines', align: 'right' },
    ...auditColumns<GoodsReceiptItem>(),
  ];

  const loadFromPo = async (poId: string) => {
    if (!poId) return;
    try {
      const res = await apiClient.get(`/purchase-orders/${poId}`);
      const d = res.data.data;
      form.setField('warehousePublicId', String(d.warehousePublicId));
      setLines(d.lines.map((l: { productPublicId: string; quantity: number }) => ({
        productPublicId: String(l.productPublicId), quantity: l.quantity,
      })));
    } catch {
      showError('Could not load PO lines.');
    }
  };

  const openCreate = () => {
    setPoPublicId('');
    form.reset({ warehousePublicId: '', purchaseOrderPublicId: '' });
    setLines([]);
    setLineError(null);
    form.setSubmitted(false);
    setOpen(true);
  };

  const save = async () => {
    form.setSubmitted(true);
    const linesErr = validateReceiptLines(lines);
    setLineError(linesErr);
    if (!form.validate() || linesErr) return;
    try {
      await apiClient.post('/goods-receipts', {
        purchaseOrderPublicId: poPublicId || null,
        warehousePublicId: form.values.warehousePublicId,
        lines,
      });
      showSuccess('Goods receipt created — complete it to post stock.');
      setOpen(false);
      void reload();
    } catch (err) {
      showError(getApiErrorMessage(err));
    }
  };

  const complete = async () => {
    if (!selectedId) return;
    try {
      await apiClient.post(`/goods-receipts/${selectedId}/complete`);
      showSuccess('Receipt completed — stock increased in warehouse.');
      void reload();
    } catch (err) {
      showError(getApiErrorMessage(err));
    }
  };

  const remove = async () => {
    if (!selectedId) return;
    try {
      await apiClient.delete(`/goods-receipts/${selectedId}`);
      showSuccess('Goods receipt cancelled.');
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
        title="Real-world flow: Inbound receiving"
        steps={[
          'Truck arrives — receiver creates a Goods Receipt (GRN) for the destination warehouse.',
          'Link an approved PO to auto-fill expected lines, or enter ad-hoc receipt lines.',
          'Click Complete Receipt to post quantities into inventory (creates stock if SKU is new at that site).',
        ]}
      />
      <DataGridPanel
        title="Goods Receipt"
        subtitle="Receive inbound stock against purchase orders"
        columns={columns}
        rows={items}
        loading={loading}
        error={error}
        search={search}
        onSearchChange={setSearch}
        selectedId={selectedId}
        onSelect={setSelectedId}
        onAdd={hasPermission('GoodsReceipt.Create') ? openCreate : undefined}
        onDelete={hasPermission('GoodsReceipt.Delete') && isPending ? () => setConfirmOpen(true) : undefined}
        onExport={() => exportToCsv('goods-receipts', columns, items)}
        addLabel="Create Receipt"
        page={page}
        pageSize={pageSize}
        totalCount={totalCount}
        onPageChange={setPage}
        onPageSizeChange={setPageSize}
        extraActions={
          selected && isPending && hasPermission('GoodsReceipt.Approve') ? (
            <Button variant="contained" color="success" startIcon={<LocalShippingOutlinedIcon />} onClick={() => void complete()}>
              Complete Receipt
            </Button>
          ) : undefined
        }
      />
      <Dialog open={open} onClose={() => setOpen(false)} fullWidth maxWidth="md">
        <DialogTitle>Create Goods Receipt</DialogTitle>
        <DialogContent>
          <Stack spacing={2} sx={{ mt: 1 }}>
            <FormValidationAlert show={form.submitted && (Object.keys(form.errors).length > 0 || Boolean(lineError))} />
            <TextField select label="Link Purchase Order (optional)" value={poPublicId}
              onChange={(e) => { setPoPublicId(e.target.value); void loadFromPo(e.target.value); }}>
              <MenuItem value=""><em>— Ad-hoc receipt —</em></MenuItem>
              {purchaseOrders.map((po) => (
                <MenuItem key={po.publicId} value={po.publicId}>{po.orderNumber} — {po.supplierName}</MenuItem>
              ))}
            </TextField>
            <SelectField label="Receiving Warehouse" required value={form.values.warehousePublicId}
              onChange={(v) => form.setField('warehousePublicId', v)}
              options={warehouses.map((w) => ({ value: w.publicId, label: w.name }))}
              error={form.hasError('warehousePublicId')} helperText={form.fieldError('warehousePublicId')} />
            <DocumentLinesEditor mode="receipt" products={products} receiptLines={lines} onReceiptChange={setLines} lineError={lineError} />
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setOpen(false)}>Cancel</Button>
          <Button variant="contained" onClick={() => void save()}>Create Receipt</Button>
        </DialogActions>
      </Dialog>
      <ConfirmDialog open={confirmOpen} title="Cancel Receipt" message="Delete this pending goods receipt?" onCancel={() => setConfirmOpen(false)} onConfirm={() => void remove()} />
    </>
  );
}
