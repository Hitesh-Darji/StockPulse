import { Button, Checkbox, Dialog, DialogActions, DialogContent, DialogTitle, FormControlLabel, Stack, TextField } from '@mui/material';
import { useEffect, useMemo, useState } from 'react';
import { apiClient } from '../api/client';
import { ConfirmDialog } from '../components/ui/ConfirmDialog';
import { DataGridPanel, type GridColumn } from '../components/ui/DataGridPanel';
import { FormValidationAlert } from '../components/ui/FormValidationAlert';
import { SelectField } from '../components/ui/SelectField';
import { StatusChip } from '../components/ui/StatusChip';
import { useSnackbar } from '../context/SnackbarContext';
import { useZodForm } from '../hooks/useZodForm';
import { usePagedList } from '../hooks/usePagedList';
import type { CategoryItem, ProductItem, SupplierItem } from '../types/management';
import { getApiErrorMessage } from '../utils/apiError';
import { exportToCsv } from '../utils/exportCsv';
import { auditColumns } from '../utils/gridColumns';
import { productSchema } from '../validation/schemas';

type FormState = {
  name: string; sku: string; categoryPublicId: string; supplierPublicId: string;
  unitPrice: number; reorderLevel: number; imageUrl: string; isActive: boolean;
};

const empty: FormState = { name: '', sku: '', categoryPublicId: '', supplierPublicId: '', unitPrice: 0, reorderLevel: 0, imageUrl: '', isActive: true };

export function ProductsPage() {
  const { showSuccess, showError } = useSnackbar();
  const [search, setSearch] = useState('');
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [open, setOpen] = useState(false);
  const [editing, setEditing] = useState(false);
  const [confirmOpen, setConfirmOpen] = useState(false);
  const form = useZodForm(productSchema, empty);
  const [categories, setCategories] = useState<CategoryItem[]>([]);
  const [suppliers, setSuppliers] = useState<SupplierItem[]>([]);
  const { items, error, loading, reload, page, setPage, pageSize, setPageSize, totalCount } = usePagedList<ProductItem>('/products', search);
  const selected = useMemo(() => items.find((x) => x.publicId === selectedId) ?? null, [items, selectedId]);

  useEffect(() => {
    void Promise.all([
      apiClient.get('/categories?pageNumber=1&pageSize=100'),
      apiClient.get('/suppliers?pageNumber=1&pageSize=100'),
    ]).then(([c, s]) => {
      setCategories(c.data.data.items);
      setSuppliers(s.data.data.items);
    });
  }, []);

  const columns: GridColumn<ProductItem>[] = [
    { id: 'name', label: 'Product' },
    { id: 'sku', label: 'SKU' },
    { id: 'categoryName', label: 'Category' },
    { id: 'supplierName', label: 'Supplier' },
    { id: 'unitPrice', label: 'Price', align: 'right' },
    { id: 'reorderLevel', label: 'Reorder', align: 'right' },
    { id: 'isActive', label: 'Status', render: (r) => <StatusChip label={r.isActive ? 'Active' : 'Inactive'} /> },
    ...auditColumns<ProductItem>(),
  ];

  const save = async () => {
    form.setSubmitted(true);
    if (!form.validate()) return;
    try {
      if (editing && selectedId) await apiClient.put(`/products/${selectedId}`, form.values);
      else await apiClient.post('/products', form.values);
      showSuccess(editing ? 'Product updated.' : 'Product created.');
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
      await apiClient.delete(`/products/${selectedId}`);
      showSuccess('Product deleted.');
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
      <DataGridPanel title="Products" subtitle="SKU catalog with pricing and reorder levels" columns={columns} rows={items} error={error} loading={loading}
        search={search} onSearchChange={setSearch} selectedId={selectedId} onSelect={setSelectedId}
        onAdd={() => { setEditing(false); form.reset(empty); setOpen(true); }}
        onEdit={() => {
          if (!selected) return;
          setEditing(true);
          const cat = categories.find((c) => c.name === selected.categoryName);
          const sup = suppliers.find((s) => s.name === selected.supplierName);
          form.reset({
            name: selected.name,
            sku: selected.sku,
            categoryPublicId: cat?.publicId ?? '',
            supplierPublicId: sup?.publicId ?? '',
            unitPrice: selected.unitPrice,
            reorderLevel: selected.reorderLevel,
            imageUrl: '',
            isActive: selected.isActive,
          });
          setOpen(true);
        }}
        onDelete={() => setConfirmOpen(true)}
        onExport={() => exportToCsv('products', columns, items)}
        addLabel="Add Product"
        page={page}
        pageSize={pageSize}
        totalCount={totalCount}
        onPageChange={setPage}
        onPageSizeChange={setPageSize} />
      <Dialog open={open} onClose={() => setOpen(false)} fullWidth maxWidth="sm">
        <DialogTitle>{editing ? 'Edit Product' : 'Add Product'}</DialogTitle>
        <DialogContent>
          <Stack spacing={2} sx={{ mt: 1 }}>
            <FormValidationAlert show={form.submitted && Object.keys(form.errors).length > 0} />
            <TextField label="Name" required value={form.values.name} onChange={(e) => form.setField('name', e.target.value)}
              error={form.hasError('name')} helperText={form.fieldError('name')} />
            <TextField label="SKU" required value={form.values.sku} onChange={(e) => form.setField('sku', e.target.value)}
              error={form.hasError('sku')} helperText={form.fieldError('sku')} />
            <SelectField label="Category" required value={form.values.categoryPublicId}
              onChange={(v) => form.setField('categoryPublicId', v)}
              options={categories.map((c) => ({ value: c.publicId, label: c.name }))}
              error={form.hasError('categoryPublicId')} helperText={form.fieldError('categoryPublicId')} />
            <SelectField label="Supplier" required value={form.values.supplierPublicId}
              onChange={(v) => form.setField('supplierPublicId', v)}
              options={suppliers.map((s) => ({ value: s.publicId, label: s.name }))}
              error={form.hasError('supplierPublicId')} helperText={form.fieldError('supplierPublicId')} />
            <TextField label="Unit Price" type="number" required
              slotProps={{ htmlInput: { min: 0, step: 0.01 } }}
              value={form.values.unitPrice} onChange={(e) => form.setField('unitPrice', Number(e.target.value))}
              error={form.hasError('unitPrice')} helperText={form.fieldError('unitPrice')} />
            <TextField label="Reorder Level" type="number"
              slotProps={{ htmlInput: { min: 0 } }}
              value={form.values.reorderLevel} onChange={(e) => form.setField('reorderLevel', Number(e.target.value))}
              error={form.hasError('reorderLevel')} helperText={form.fieldError('reorderLevel')} />
            <FormControlLabel control={<Checkbox checked={form.values.isActive}
              onChange={(e) => form.setField('isActive', e.target.checked)} />} label="Active" />
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setOpen(false)}>Cancel</Button>
          <Button variant="contained" onClick={() => void save()}>{editing ? 'Update' : 'Create'}</Button>
        </DialogActions>
      </Dialog>
      <ConfirmDialog open={confirmOpen} title="Delete Product" message={`Soft-delete product "${selected?.name ?? ''}"?`} onCancel={() => setConfirmOpen(false)} onConfirm={() => void remove()} />
    </>
  );
}
