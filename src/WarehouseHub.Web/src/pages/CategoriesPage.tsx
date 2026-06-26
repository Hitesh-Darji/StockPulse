import { Alert, Button, Checkbox, Dialog, DialogActions, DialogContent, DialogTitle, FormControlLabel, Stack, TextField } from '@mui/material';
import { useMemo, useState } from 'react';
import { apiClient } from '../api/client';
import { ConfirmDialog } from '../components/ui/ConfirmDialog';
import { DataGridPanel, type GridColumn } from '../components/ui/DataGridPanel';
import { StatusChip } from '../components/ui/StatusChip';
import { useSnackbar } from '../context/SnackbarContext';
import { useZodForm } from '../hooks/useZodForm';
import { usePagedList } from '../hooks/usePagedList';
import type { CategoryItem } from '../types/management';
import { getApiErrorMessage } from '../utils/apiError';
import { exportToCsv } from '../utils/exportCsv';
import { auditColumns } from '../utils/gridColumns';
import { categorySchema } from '../validation/schemas';

type FormState = { name: string; code: string; description: string; isActive: boolean };
const empty: FormState = { name: '', code: '', description: '', isActive: true };

export function CategoriesPage() {
  const { showSuccess, showError } = useSnackbar();
  const [search, setSearch] = useState('');
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [open, setOpen] = useState(false);
  const [editing, setEditing] = useState(false);
  const [confirmOpen, setConfirmOpen] = useState(false);
  const form = useZodForm(categorySchema, empty);
  const { items, error, loading, reload, page, setPage, pageSize, setPageSize, totalCount } = usePagedList<CategoryItem>('/categories', search);
  const selected = useMemo(() => items.find((x) => x.publicId === selectedId) ?? null, [items, selectedId]);

  const columns: GridColumn<CategoryItem>[] = [
    { id: 'name', label: 'Name' },
    { id: 'code', label: 'Code' },
    { id: 'description', label: 'Description' },
    { id: 'isActive', label: 'Status', render: (r) => <StatusChip label={r.isActive ? 'Active' : 'Inactive'} /> },
    ...auditColumns<CategoryItem>(),
  ];

  const openCreate = () => {
    setEditing(false);
    form.reset(empty);
    setOpen(true);
  };

  const openEdit = () => {
    if (!selected) return;
    setEditing(true);
    form.reset({ name: selected.name, code: selected.code, description: selected.description ?? '', isActive: selected.isActive });
    setOpen(true);
  };

  const save = async () => {
    form.setSubmitted(true);
    if (!form.validate()) return;
    try {
      if (editing && selectedId) await apiClient.put(`/categories/${selectedId}`, form.values);
      else await apiClient.post('/categories', form.values);
      showSuccess(editing ? 'Category updated.' : 'Category created.');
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
      await apiClient.delete(`/categories/${selectedId}`);
      showSuccess('Category deleted.');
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
      <DataGridPanel title="Categories" subtitle="Product category master data" columns={columns} rows={items} error={error} loading={loading}
        search={search} onSearchChange={setSearch} selectedId={selectedId} onSelect={setSelectedId}
        onAdd={openCreate}
        onEdit={openEdit}
        onDelete={() => setConfirmOpen(true)}
        onExport={() => exportToCsv('categories', columns, items)}
        addLabel="Add Category"
        page={page}
        pageSize={pageSize}
        totalCount={totalCount}
        onPageChange={setPage}
        onPageSizeChange={setPageSize} />
      <Dialog open={open} onClose={() => setOpen(false)} fullWidth maxWidth="sm">
        <DialogTitle>{editing ? 'Edit Category' : 'Add Category'}</DialogTitle>
        <DialogContent>
          <Stack spacing={2} sx={{ mt: 1 }}>
            {form.submitted && Object.keys(form.errors).length > 0 && (
              <Alert severity="warning">Please fix the highlighted fields.</Alert>
            )}
            <TextField label="Name" required value={form.values.name}
              onChange={(e) => form.setField('name', e.target.value)}
              error={form.hasError('name')} helperText={form.fieldError('name')} />
            <TextField label="Code" required value={form.values.code}
              onChange={(e) => form.setField('code', e.target.value)}
              error={form.hasError('code')} helperText={form.fieldError('code')} />
            <TextField label="Description" value={form.values.description}
              onChange={(e) => form.setField('description', e.target.value)}
              multiline minRows={2} />
            <FormControlLabel control={<Checkbox checked={form.values.isActive}
              onChange={(e) => form.setField('isActive', e.target.checked)} />} label="Active" />
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setOpen(false)}>Cancel</Button>
          <Button variant="contained" onClick={() => void save()}>{editing ? 'Update' : 'Create'}</Button>
        </DialogActions>
      </Dialog>
      <ConfirmDialog open={confirmOpen} title="Delete Category" message={`Soft-delete category "${selected?.name ?? ''}"?`} onCancel={() => setConfirmOpen(false)} onConfirm={() => void remove()} />
    </>
  );
}
