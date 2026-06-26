import { Button, Checkbox, Dialog, DialogActions, DialogContent, DialogTitle, FormControlLabel, Stack, TextField } from '@mui/material';
import { useMemo, useState } from 'react';
import { apiClient } from '../api/client';
import { ConfirmDialog } from '../components/ui/ConfirmDialog';
import { DataGridPanel, type GridColumn } from '../components/ui/DataGridPanel';
import { FormValidationAlert } from '../components/ui/FormValidationAlert';
import { StatusChip } from '../components/ui/StatusChip';
import { useAuth } from '../context/AuthContext';
import { useSnackbar } from '../context/SnackbarContext';
import { useZodForm } from '../hooks/useZodForm';
import { usePagedList } from '../hooks/usePagedList';
import type { WarehouseItem } from '../types/management';
import { getApiErrorMessage } from '../utils/apiError';
import { exportToCsv } from '../utils/exportCsv';
import { auditColumns } from '../utils/gridColumns';
import { warehouseSchema } from '../validation/schemas';

type FormState = { name: string; code: string; location: string; isActive: boolean };
const empty: FormState = { name: '', code: '', location: '', isActive: true };

export function WarehousesPage() {
  const { showSuccess, showError } = useSnackbar();
  const { hasPermission } = useAuth();
  const [search, setSearch] = useState('');
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [open, setOpen] = useState(false);
  const [editing, setEditing] = useState(false);
  const [confirmOpen, setConfirmOpen] = useState(false);
  const form = useZodForm(warehouseSchema, empty);
  const { items, error, loading, reload, page, setPage, pageSize, setPageSize, totalCount } = usePagedList<WarehouseItem>('/warehouses', search);
  const selected = useMemo(() => items.find((x) => x.publicId === selectedId) ?? null, [items, selectedId]);

  const columns: GridColumn<WarehouseItem>[] = [
    { id: 'name', label: 'Name' },
    { id: 'code', label: 'Code' },
    { id: 'location', label: 'Location' },
    { id: 'isActive', label: 'Status', render: (r) => <StatusChip label={r.isActive ? 'Active' : 'Inactive'} /> },
    ...auditColumns<WarehouseItem>(),
  ];

  const save = async () => {
    form.setSubmitted(true);
    if (!form.validate()) return;
    try {
      if (editing && selectedId) await apiClient.put(`/warehouses/${selectedId}`, form.values);
      else await apiClient.post('/warehouses', form.values);
      showSuccess(editing ? 'Warehouse updated.' : 'Warehouse created.');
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
      await apiClient.delete(`/warehouses/${selectedId}`);
      showSuccess('Warehouse deleted.');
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
      <DataGridPanel
        title="Warehouses"
        subtitle="Manage warehouse locations and status"
        columns={columns}
        rows={items}
        loading={loading}
        error={error}
        search={search}
        onSearchChange={setSearch}
        selectedId={selectedId}
        onSelect={setSelectedId}
        onAdd={hasPermission('Warehouse.Create') ? () => { setEditing(false); form.reset(empty); setOpen(true); } : undefined}
        onEdit={hasPermission('Warehouse.Edit') ? () => {
          if (!selected) return;
          setEditing(true);
          form.reset({ name: selected.name, code: selected.code, location: selected.location, isActive: selected.isActive });
          setOpen(true);
        } : undefined}
        onDelete={hasPermission('Warehouse.Delete') ? () => setConfirmOpen(true) : undefined}
        onExport={() => exportToCsv('warehouses', columns, items)}
        addLabel="Add Warehouse"
        page={page}
        pageSize={pageSize}
        totalCount={totalCount}
        onPageChange={setPage}
        onPageSizeChange={setPageSize}
      />
      <Dialog open={open} onClose={() => setOpen(false)} fullWidth maxWidth="sm">
        <DialogTitle>{editing ? 'Edit Warehouse' : 'Add Warehouse'}</DialogTitle>
        <DialogContent>
          <Stack spacing={2} sx={{ mt: 1 }}>
            <FormValidationAlert show={form.submitted && Object.keys(form.errors).length > 0} />
            <TextField label="Name" required value={form.values.name} onChange={(e) => form.setField('name', e.target.value)}
              error={form.hasError('name')} helperText={form.fieldError('name')} />
            <TextField label="Code" required value={form.values.code} onChange={(e) => form.setField('code', e.target.value)}
              error={form.hasError('code')} helperText={form.fieldError('code')} />
            <TextField label="Location" required value={form.values.location} onChange={(e) => form.setField('location', e.target.value)}
              error={form.hasError('location')} helperText={form.fieldError('location')} />
            <FormControlLabel control={<Checkbox checked={form.values.isActive}
              onChange={(e) => form.setField('isActive', e.target.checked)} />} label="Active" />
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setOpen(false)}>Cancel</Button>
          <Button variant="contained" onClick={() => void save()}>{editing ? 'Update' : 'Create'}</Button>
        </DialogActions>
      </Dialog>
      <ConfirmDialog open={confirmOpen} title="Delete Warehouse" message={`Soft-delete warehouse "${selected?.name ?? ''}"?`} onCancel={() => setConfirmOpen(false)} onConfirm={() => void remove()} />
    </>
  );
}
