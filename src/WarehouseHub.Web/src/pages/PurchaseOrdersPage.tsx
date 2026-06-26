import { Button, Dialog, DialogActions, DialogContent, DialogTitle, Stack, Typography } from '@mui/material';
import ThumbUpOutlinedIcon from '@mui/icons-material/ThumbUpOutlined';
import { useMemo, useState } from 'react';
import { apiClient } from '../api/client';
import { ConfirmDialog } from '../components/ui/ConfirmDialog';
import { DataGridPanel, type GridColumn } from '../components/ui/DataGridPanel';
import { DocumentLinesEditor, type PoLine } from '../components/ui/DocumentLinesEditor';
import { FormValidationAlert } from '../components/ui/FormValidationAlert';
import { SelectField } from '../components/ui/SelectField';
import { StatusChip } from '../components/ui/StatusChip';
import { WorkflowBanner } from '../components/ui/WorkflowBanner';
import { useAuth } from '../context/AuthContext';
import { useSnackbar } from '../context/SnackbarContext';
import { useMasterLookups } from '../hooks/useMasterLookups';
import { useZodForm } from '../hooks/useZodForm';
import { usePagedList } from '../hooks/usePagedList';
import type { PurchaseOrderItem } from '../types/management';
import { getApiErrorMessage } from '../utils/apiError';
import { exportToCsv } from '../utils/exportCsv';
import { auditColumns } from '../utils/gridColumns';
import { purchaseOrderSchema, validatePurchaseLines } from '../validation/schemas';

export function PurchaseOrdersPage() {
  const { showSuccess, showError } = useSnackbar();
  const { hasPermission } = useAuth();
  const { warehouses, products, suppliers } = useMasterLookups();
  const [search, setSearch] = useState('');
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [open, setOpen] = useState(false);
  const [editing, setEditing] = useState(false);
  const [confirmOpen, setConfirmOpen] = useState(false);
  const [lines, setLines] = useState<PoLine[]>([]);
  const [lineError, setLineError] = useState<string | null>(null);
  const headerForm = useZodForm(purchaseOrderSchema, { supplierPublicId: '', warehousePublicId: '' });
  const { items, error, loading, reload, page, setPage, pageSize, setPageSize, totalCount } = usePagedList<PurchaseOrderItem>('/purchase-orders', search);

  const selected = useMemo(() => items.find((x) => x.publicId === selectedId) ?? null, [items, selectedId]);
  const isPending = selected?.status === 'Pending';

  const columns: GridColumn<PurchaseOrderItem>[] = [
    { id: 'orderNumber', label: 'Order #' },
    { id: 'supplierName', label: 'Supplier' },
    { id: 'warehouseName', label: 'Deliver To' },
    { id: 'status', label: 'Status', render: (r) => <StatusChip label={r.status} /> },
    { id: 'orderDate', label: 'Date', render: (r) => new Date(r.orderDate).toLocaleDateString() },
    { id: 'totalAmount', label: 'Total (INR)', align: 'right', render: (r) => r.totalAmount.toLocaleString() },
    { id: 'lineCount', label: 'Lines', align: 'right' },
    ...auditColumns<PurchaseOrderItem>(),
  ];

  const resetForm = () => {
    headerForm.reset({ supplierPublicId: '', warehousePublicId: '' });
    setLines([]);
    setLineError(null);
    headerForm.setSubmitted(false);
  };

  const openCreate = () => { setEditing(false); resetForm(); setOpen(true); };

  const openEdit = async () => {
    if (!selectedId) return;
    try {
      const res = await apiClient.get(`/purchase-orders/${selectedId}`);
      const d = res.data.data;
      setEditing(true);
      headerForm.reset({ supplierPublicId: String(d.supplierPublicId), warehousePublicId: String(d.warehousePublicId) });
      setLines(d.lines.map((l: { productPublicId: string; quantity: number; unitPrice: number }) => ({
        productPublicId: String(l.productPublicId), quantity: l.quantity, unitPrice: l.unitPrice,
      })));
      setOpen(true);
    } catch (err) {
      showError(getApiErrorMessage(err));
    }
  };

  const save = async () => {
    headerForm.setSubmitted(true);
    const linesErr = validatePurchaseLines(lines);
    setLineError(linesErr);
    if (!headerForm.validate() || linesErr) return;

    const payload = { supplierPublicId: headerForm.values.supplierPublicId, warehousePublicId: headerForm.values.warehousePublicId, lines };
    try {
      if (editing && selectedId) {
        await apiClient.put(`/purchase-orders/${selectedId}`, payload);
        showSuccess('Purchase order updated.');
      } else {
        await apiClient.post('/purchase-orders', payload);
        showSuccess('Purchase order created — awaiting manager approval.');
      }
      setOpen(false);
      setSelectedId(null);
      void reload();
    } catch (err) {
      showError(getApiErrorMessage(err));
    }
  };

  const approve = async () => {
    if (!selectedId) return;
    try {
      await apiClient.post(`/purchase-orders/${selectedId}/approve`);
      showSuccess('PO approved — ready for goods receipt.');
      void reload();
    } catch (err) {
      showError(getApiErrorMessage(err));
    }
  };

  const remove = async () => {
    if (!selectedId) return;
    try {
      await apiClient.delete(`/purchase-orders/${selectedId}`);
      showSuccess('Purchase order cancelled.');
      setSelectedId(null);
      setConfirmOpen(false);
      void reload();
    } catch (err) {
      showError(getApiErrorMessage(err));
      setConfirmOpen(false);
    }
  };

  const lineTotal = lines.reduce((s, l) => s + l.quantity * l.unitPrice, 0);

  return (
    <>
      <WorkflowBanner
        title="Real-world flow: Procurement"
        steps={[
          'Buyer creates PO with supplier, delivery warehouse, and line items (SKU × qty × price).',
          'Manager approves the PO — status moves to Approved.',
          'Warehouse team creates a Goods Receipt against the PO when shipment arrives.',
          'Completing the receipt increases stock automatically.',
        ]}
      />
      <DataGridPanel
        title="Purchase Orders"
        subtitle="Procurement from supplier to warehouse"
        columns={columns}
        rows={items}
        loading={loading}
        error={error}
        search={search}
        onSearchChange={setSearch}
        selectedId={selectedId}
        onSelect={setSelectedId}
        onAdd={hasPermission('Purchase.Create') ? openCreate : undefined}
        onEdit={hasPermission('Purchase.Edit') && isPending ? () => void openEdit() : undefined}
        onDelete={hasPermission('Purchase.Delete') && isPending ? () => setConfirmOpen(true) : undefined}
        onExport={() => exportToCsv('purchase-orders', columns, items)}
        addLabel="Create PO"
        page={page}
        pageSize={pageSize}
        totalCount={totalCount}
        onPageChange={setPage}
        onPageSizeChange={setPageSize}
        extraActions={
          selected && isPending && hasPermission('Purchase.Approve') ? (
            <Button variant="contained" color="success" startIcon={<ThumbUpOutlinedIcon />} onClick={() => void approve()}>
              Approve PO
            </Button>
          ) : undefined
        }
      />
      <Dialog open={open} onClose={() => setOpen(false)} fullWidth maxWidth="md">
        <DialogTitle>{editing ? 'Edit Purchase Order' : 'Create Purchase Order'}</DialogTitle>
        <DialogContent>
          <Stack spacing={2} sx={{ mt: 1 }}>
            <FormValidationAlert show={headerForm.submitted && (Object.keys(headerForm.errors).length > 0 || Boolean(lineError))} />
            <SelectField label="Supplier" required value={headerForm.values.supplierPublicId}
              onChange={(v) => headerForm.setField('supplierPublicId', v)}
              options={suppliers.map((s) => ({ value: s.publicId, label: s.name }))}
              error={headerForm.hasError('supplierPublicId')} helperText={headerForm.fieldError('supplierPublicId')} />
            <SelectField label="Deliver To Warehouse" required value={headerForm.values.warehousePublicId}
              onChange={(v) => headerForm.setField('warehousePublicId', v)}
              options={warehouses.map((w) => ({ value: w.publicId, label: w.name }))}
              error={headerForm.hasError('warehousePublicId')} helperText={headerForm.fieldError('warehousePublicId')} />
            <DocumentLinesEditor mode="purchase" products={products} purchaseLines={lines} onPurchaseChange={setLines} lineError={lineError} />
            <Typography align="right" sx={{ fontWeight: 700 }}>Total: ₹{lineTotal.toLocaleString()}</Typography>
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setOpen(false)}>Cancel</Button>
          <Button variant="contained" onClick={() => void save()}>{editing ? 'Update' : 'Create PO'}</Button>
        </DialogActions>
      </Dialog>
      <ConfirmDialog open={confirmOpen} title="Cancel PO" message="Soft-delete this pending purchase order?" onCancel={() => setConfirmOpen(false)} onConfirm={() => void remove()} />
    </>
  );
}
