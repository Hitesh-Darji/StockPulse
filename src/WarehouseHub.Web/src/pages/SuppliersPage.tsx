import { Button, Checkbox, Dialog, DialogActions, DialogContent, DialogTitle, FormControlLabel, Stack, TextField } from '@mui/material';
import { useMemo, useState } from 'react';
import { apiClient } from '../api/client';
import { ConfirmDialog } from '../components/ui/ConfirmDialog';
import { DataGridPanel, type GridColumn } from '../components/ui/DataGridPanel';
import { FormValidationAlert } from '../components/ui/FormValidationAlert';
import { StatusChip } from '../components/ui/StatusChip';
import { useSnackbar } from '../context/SnackbarContext';
import { useZodForm } from '../hooks/useZodForm';
import { usePagedList } from '../hooks/usePagedList';
import type { SupplierItem } from '../types/management';
import { getApiErrorMessage } from '../utils/apiError';
import { exportToCsv } from '../utils/exportCsv';
import { auditColumns } from '../utils/gridColumns';
import { supplierSchema } from '../validation/schemas';

type FormState = { name: string; code: string; contactPerson: string; phone: string; email: string; isActive: boolean };
const empty: FormState = { name: '', code: '', contactPerson: '', phone: '', email: '', isActive: true };

export function SuppliersPage() {
  const { showSuccess, showError } = useSnackbar();
  const [search, setSearch] = useState('');
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [open, setOpen] = useState(false);
  const [editing, setEditing] = useState(false);
  const [confirmOpen, setConfirmOpen] = useState(false);
  const form = useZodForm(supplierSchema, empty);
  const { items, error, loading, reload, page, setPage, pageSize, setPageSize, totalCount } = usePagedList<SupplierItem>('/suppliers', search);
  const selected = useMemo(() => items.find((x) => x.publicId === selectedId) ?? null, [items, selectedId]);

  const columns: GridColumn<SupplierItem>[] = [
    { id: 'name', label: 'Name' },
    { id: 'code', label: 'Code' },
    { id: 'contactPerson', label: 'Contact' },
    { id: 'phone', label: 'Phone' },
    { id: 'email', label: 'Email' },
    { id: 'isActive', label: 'Status', render: (r) => <StatusChip label={r.isActive ? 'Active' : 'Inactive'} /> },
    ...auditColumns<SupplierItem>(),
  ];

  const save = async () => {
    form.setSubmitted(true);
    if (!form.validate()) return;
    try {
      if (editing && selectedId) await apiClient.put(`/suppliers/${selectedId}`, form.values);
      else await apiClient.post('/suppliers', form.values);
      showSuccess(editing ? 'Supplier updated.' : 'Supplier created.');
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
      await apiClient.delete(`/suppliers/${selectedId}`);
      showSuccess('Supplier deleted.');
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
      <DataGridPanel title="Suppliers" subtitle="Vendor and supplier directory" columns={columns} rows={items} error={error} loading={loading}
        search={search} onSearchChange={setSearch} selectedId={selectedId} onSelect={setSelectedId}
        onAdd={() => { setEditing(false); form.reset(empty); setOpen(true); }}
        onEdit={() => {
          if (!selected) return;
          setEditing(true);
          form.reset({ name: selected.name, code: selected.code, contactPerson: selected.contactPerson, phone: selected.phone, email: selected.email, isActive: selected.isActive });
          setOpen(true);
        }}
        onDelete={() => setConfirmOpen(true)}
        onExport={() => exportToCsv('suppliers', columns, items)}
        addLabel="Add Supplier"
        page={page}
        pageSize={pageSize}
        totalCount={totalCount}
        onPageChange={setPage}
        onPageSizeChange={setPageSize} />
      <Dialog open={open} onClose={() => setOpen(false)} fullWidth maxWidth="sm">
        <DialogTitle>{editing ? 'Edit Supplier' : 'Add Supplier'}</DialogTitle>
        <DialogContent>
          <Stack spacing={2} sx={{ mt: 1 }}>
            <FormValidationAlert show={form.submitted && Object.keys(form.errors).length > 0} />
            <TextField label="Name" required value={form.values.name} onChange={(e) => form.setField('name', e.target.value)}
              error={form.hasError('name')} helperText={form.fieldError('name')} />
            <TextField label="Code" required value={form.values.code} onChange={(e) => form.setField('code', e.target.value)}
              error={form.hasError('code')} helperText={form.fieldError('code')} />
            <TextField label="Contact Person" value={form.values.contactPerson} onChange={(e) => form.setField('contactPerson', e.target.value)} />
            <TextField label="Phone" value={form.values.phone} onChange={(e) => form.setField('phone', e.target.value)} />
            <TextField label="Email" type="email" value={form.values.email} onChange={(e) => form.setField('email', e.target.value)}
              error={form.hasError('email')} helperText={form.fieldError('email')} />
            <FormControlLabel control={<Checkbox checked={form.values.isActive}
              onChange={(e) => form.setField('isActive', e.target.checked)} />} label="Active" />
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setOpen(false)}>Cancel</Button>
          <Button variant="contained" onClick={() => void save()}>{editing ? 'Update' : 'Create'}</Button>
        </DialogActions>
      </Dialog>
      <ConfirmDialog open={confirmOpen} title="Delete Supplier" message={`Soft-delete supplier "${selected?.name ?? ''}"?`} onCancel={() => setConfirmOpen(false)} onConfirm={() => void remove()} />
    </>
  );
}
