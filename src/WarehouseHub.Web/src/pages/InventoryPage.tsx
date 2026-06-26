import {
  Button,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Stack,
  TextField,
} from '@mui/material';
import CheckCircleOutlinedIcon from '@mui/icons-material/CheckCircleOutlined';
import { useState } from 'react';
import { apiClient } from '../api/client';
import { ConfirmDialog } from '../components/ui/ConfirmDialog';
import { DataGridPanel, type GridColumn } from '../components/ui/DataGridPanel';
import { FormValidationAlert } from '../components/ui/FormValidationAlert';
import { SelectField } from '../components/ui/SelectField';
import { StatusChip } from '../components/ui/StatusChip';
import { WorkflowBanner } from '../components/ui/WorkflowBanner';
import { useAuth } from '../context/AuthContext';
import { useSnackbar } from '../context/SnackbarContext';
import { useMasterLookups } from '../hooks/useMasterLookups';
import { useZodForm } from '../hooks/useZodForm';
import { usePagedList } from '../hooks/usePagedList';
import type { InventoryItem } from '../types/management';
import { getApiErrorMessage } from '../utils/apiError';
import { exportToCsv } from '../utils/exportCsv';
import { auditColumns } from '../utils/gridColumns';
import { inventoryCreateSchema, inventoryUpdateSchema } from '../validation/schemas';

type CreateForm = { warehousePublicId: string; productPublicId: string; quantityOnHand: number };

const emptyCreate: CreateForm = { warehousePublicId: '', productPublicId: '', quantityOnHand: 0 };

export function InventoryPage() {
  const { showSuccess, showError } = useSnackbar();
  const { hasPermission } = useAuth();
  const { warehouses, products } = useMasterLookups();
  const [search, setSearch] = useState('');
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [open, setOpen] = useState(false);
  const [editing, setEditing] = useState(false);
  const [confirmOpen, setConfirmOpen] = useState(false);
  const createForm = useZodForm(inventoryCreateSchema, emptyCreate);
  const editForm = useZodForm(inventoryUpdateSchema, { quantityOnHand: 0 });
  const { items, error, loading, reload, page, setPage, pageSize, setPageSize, totalCount } = usePagedList<InventoryItem>('/inventory', search);

  const columns: GridColumn<InventoryItem>[] = [
    { id: 'warehouseName', label: 'Warehouse' },
    { id: 'productName', label: 'Product' },
    { id: 'productSku', label: 'SKU' },
    { id: 'quantityOnHand', label: 'On Hand', align: 'right' },
    { id: 'reorderLevel', label: 'Reorder', align: 'right' },
    { id: 'isLowStock', label: 'Status', render: (r) => <StatusChip label={r.isLowStock ? 'Low Stock' : 'OK'} /> },
    ...auditColumns<InventoryItem>(),
  ];

  const openCreate = () => {
    setEditing(false);
    createForm.reset(emptyCreate);
    setOpen(true);
  };

  const openEdit = async () => {
    if (!selectedId) return;
    try {
      const res = await apiClient.get(`/inventory/${selectedId}`);
      const d = res.data.data;
      setEditing(true);
      editForm.reset({ quantityOnHand: d.quantityOnHand });
      createForm.reset({ warehousePublicId: d.warehousePublicId, productPublicId: d.productPublicId, quantityOnHand: d.quantityOnHand });
      setOpen(true);
    } catch (err) {
      showError(getApiErrorMessage(err));
    }
  };

  const save = async () => {
    if (editing) {
      editForm.setSubmitted(true);
      if (!editForm.validate()) return;
      try {
        await apiClient.put(`/inventory/${selectedId}`, editForm.values);
        showSuccess('Stock quantity updated.');
        setOpen(false);
        setSelectedId(null);
        void reload();
      } catch (err) {
        showError(getApiErrorMessage(err));
      }
      return;
    }

    createForm.setSubmitted(true);
    if (!createForm.validate()) return;
    try {
      await apiClient.post('/inventory', createForm.values);
      showSuccess('Inventory record created — product is now stocked at this warehouse.');
      setOpen(false);
      setSelectedId(null);
      void reload();
    } catch (err) {
      showError(getApiErrorMessage(err));
    }
  };

  const remove = async () => {
    if (!selectedId) return;
    try {
      await apiClient.delete(`/inventory/${selectedId}`);
      showSuccess('Inventory record removed.');
      setSelectedId(null);
      setConfirmOpen(false);
      void reload();
    } catch (err) {
      showError(getApiErrorMessage(err));
      setConfirmOpen(false);
    }
  };

  const activeForm = editing ? editForm : createForm;

  return (
    <>
      <WorkflowBanner
        title="Real-world flow: Opening stock"
        steps={[
          'Use Add Stock when a SKU is stocked at a warehouse for the first time (e.g. new store opening, new product launch).',
          'Set opening quantity on hand — this creates the bin-level record.',
          'Later changes from receipts, transfers, and adjustments update these quantities automatically.',
        ]}
      />
      <DataGridPanel
        title="Inventory"
        subtitle="Live stock on hand by warehouse and SKU"
        columns={columns}
        rows={items}
        loading={loading}
        error={error}
        search={search}
        onSearchChange={setSearch}
        selectedId={selectedId}
        onSelect={setSelectedId}
        onAdd={hasPermission('Inventory.Create') ? openCreate : undefined}
        onEdit={hasPermission('Inventory.Edit') ? () => void openEdit() : undefined}
        onDelete={hasPermission('Inventory.Delete') ? () => setConfirmOpen(true) : undefined}
        onExport={() => exportToCsv('inventory', columns, items)}
        addLabel="Add Stock"
        page={page}
        pageSize={pageSize}
        totalCount={totalCount}
        onPageChange={setPage}
        onPageSizeChange={setPageSize}
      />
      <Dialog open={open} onClose={() => setOpen(false)} fullWidth maxWidth="sm">
        <DialogTitle>{editing ? 'Adjust Quantity' : 'Add Stock Record'}</DialogTitle>
        <DialogContent>
          <Stack spacing={2} sx={{ mt: 1 }}>
            <FormValidationAlert show={activeForm.submitted && Object.keys(activeForm.errors).length > 0} />
            <SelectField label="Warehouse" required disabled={editing}
              value={createForm.values.warehousePublicId}
              onChange={(v) => createForm.setField('warehousePublicId', v)}
              options={warehouses.map((w) => ({ value: w.publicId, label: w.name }))}
              error={!editing && createForm.hasError('warehousePublicId')}
              helperText={!editing ? createForm.fieldError('warehousePublicId') : undefined} />
            <SelectField label="Product" required disabled={editing}
              value={createForm.values.productPublicId}
              onChange={(v) => createForm.setField('productPublicId', v)}
              options={products.map((p) => ({ value: p.publicId, label: `${p.name} (${p.sku})` }))}
              error={!editing && createForm.hasError('productPublicId')}
              helperText={!editing ? createForm.fieldError('productPublicId') : undefined} />
            <TextField type="number" label="Quantity On Hand" required
              slotProps={{ htmlInput: { min: 0 } }}
              value={editing ? editForm.values.quantityOnHand : createForm.values.quantityOnHand}
              onChange={(e) => {
                const qty = Number(e.target.value);
                if (editing) editForm.setField('quantityOnHand', qty);
                else createForm.setField('quantityOnHand', qty);
              }}
              error={activeForm.hasError('quantityOnHand')}
              helperText={activeForm.fieldError('quantityOnHand')} />
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setOpen(false)}>Cancel</Button>
          <Button variant="contained" startIcon={<CheckCircleOutlinedIcon />} onClick={() => void save()}>Save</Button>
        </DialogActions>
      </Dialog>
      <ConfirmDialog open={confirmOpen} title="Remove Stock Record" message="Soft-delete this inventory record?" onCancel={() => setConfirmOpen(false)} onConfirm={() => void remove()} />
    </>
  );
}
