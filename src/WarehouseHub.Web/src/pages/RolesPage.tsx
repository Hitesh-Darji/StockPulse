import {
  Button,
  Checkbox,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  FormControlLabel,
  Stack,
  TextField,
} from '@mui/material';
import ContentCopyIcon from '@mui/icons-material/ContentCopy';
import { useEffect, useMemo, useState } from 'react';
import { apiClient } from '../api/client';
import { ConfirmDialog } from '../components/ui/ConfirmDialog';
import { DataGridPanel, type GridColumn } from '../components/ui/DataGridPanel';
import { PermissionCheckboxGrid } from '../components/ui/PermissionCheckboxGrid';
import { StatusChip } from '../components/ui/StatusChip';
import { useSnackbar } from '../context/SnackbarContext';
import { useAuth } from '../context/AuthContext';
import { usePagedList } from '../hooks/usePagedList';
import type { PermissionItem, RoleItem } from '../types/management';
import { getApiErrorMessage } from '../utils/apiError';
import { exportToCsv } from '../utils/exportCsv';
import { auditColumns } from '../utils/gridColumns';

type FormState = {
  name: string;
  description: string;
  isEnabled: boolean;
  permissionPublicIds: string[];
};

const empty: FormState = { name: '', description: '', isEnabled: true, permissionPublicIds: [] };

export function RolesPage() {
  const { showSuccess, showError } = useSnackbar();
  const { hasPermission } = useAuth();
  const [search, setSearch] = useState('');
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [open, setOpen] = useState(false);
  const [cloneOpen, setCloneOpen] = useState(false);
  const [cloneName, setCloneName] = useState('');
  const [editing, setEditing] = useState(false);
  const [confirmOpen, setConfirmOpen] = useState(false);
  const [form, setForm] = useState<FormState>(empty);
  const [permissions, setPermissions] = useState<PermissionItem[]>([]);
  const { items, error, loading, reload, page, setPage, pageSize, setPageSize, totalCount } = usePagedList<RoleItem>('/roles', search);

  const selected = useMemo(() => items.find((x) => x.publicId === selectedId) ?? null, [items, selectedId]);

  useEffect(() => {
    void apiClient.get('/permissions?pageNumber=1&pageSize=500').then((r) => setPermissions(r.data.data.items));
  }, []);

  const columns: GridColumn<RoleItem>[] = [
    { id: 'name', label: 'Role' },
    { id: 'description', label: 'Description' },
    { id: 'isEnabled', label: 'Status', render: (r) => <StatusChip label={r.isEnabled ? 'Active' : 'Disabled'} /> },
    ...auditColumns<RoleItem>(),
  ];

  const openCreate = () => {
    setEditing(false);
    setForm(empty);
    setOpen(true);
  };

  const openEdit = async () => {
    if (!selected) return;
    try {
      const permRes = await apiClient.get(`/roles/${selected.publicId}/permissions`);
      const rolePerms: { publicId: string }[] = permRes.data.data;
      setEditing(true);
      setForm({
        name: selected.name,
        description: selected.description,
        isEnabled: selected.isEnabled,
        permissionPublicIds: rolePerms.map((p) => String(p.publicId)),
      });
      setOpen(true);
    } catch (err) {
      showError(getApiErrorMessage(err, 'Unable to load role permissions.'));
    }
  };

  const save = async () => {
    try {
      if (editing && selectedId) {
        await apiClient.put(`/roles/${selectedId}`, {
          name: form.name,
          description: form.description,
          isEnabled: form.isEnabled,
        });
        await apiClient.put(`/roles/${selectedId}/permissions`, {
          permissionPublicIds: form.permissionPublicIds,
        });
        showSuccess('Role updated.');
      } else {
        const created = await apiClient.post('/roles', { name: form.name, description: form.description });
        const roleId = created.data.data.publicId as string;
        if (form.permissionPublicIds.length > 0) {
          await apiClient.put(`/roles/${roleId}/permissions`, { permissionPublicIds: form.permissionPublicIds });
        }
        showSuccess('Role created.');
      }
      setOpen(false);
      setSelectedId(null);
      void reload();
    } catch (err) {
      showError(getApiErrorMessage(err));
    }
  };

  const cloneRole = async () => {
    if (!selectedId || !cloneName.trim()) return;
    try {
      await apiClient.post(`/roles/${selectedId}/clone`, {
        name: cloneName,
        description: `Cloned from ${selected?.name ?? ''}`,
      });
      showSuccess('Role cloned.');
      setCloneOpen(false);
      setCloneName('');
      void reload();
    } catch (err) {
      showError(getApiErrorMessage(err));
    }
  };

  const remove = async () => {
    if (!selectedId) return;
    try {
      await apiClient.delete(`/roles/${selectedId}`);
      showSuccess('Role deleted.');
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
        title="Roles"
        subtitle="Define roles and assign module permissions"
        columns={columns}
        rows={items}
        loading={loading}
        error={error}
        search={search}
        onSearchChange={setSearch}
        selectedId={selectedId}
        onSelect={setSelectedId}
        onAdd={hasPermission('Roles.Create') ? openCreate : undefined}
        onEdit={hasPermission('Roles.Edit') ? () => void openEdit() : undefined}
        onDelete={hasPermission('Roles.Delete') ? () => setConfirmOpen(true) : undefined}
        onExport={() => exportToCsv('roles', columns, items)}
        addLabel="Add Role"
        page={page}
        pageSize={pageSize}
        totalCount={totalCount}
        onPageChange={setPage}
        onPageSizeChange={setPageSize}
        extraActions={
          hasPermission('Roles.Create') && selected ? (
            <Button variant="outlined" startIcon={<ContentCopyIcon />} onClick={() => { setCloneName(`${selected.name} Copy`); setCloneOpen(true); }}>
              Clone
            </Button>
          ) : undefined
        }
      />
      <Dialog open={open} onClose={() => setOpen(false)} fullWidth maxWidth="md">
        <DialogTitle>{editing ? 'Edit Role' : 'Add Role'}</DialogTitle>
        <DialogContent>
          <Stack spacing={2} sx={{ mt: 1 }}>
            <TextField label="Role Name" value={form.name} onChange={(e) => setForm({ ...form, name: e.target.value })} />
            <TextField label="Description" value={form.description} onChange={(e) => setForm({ ...form, description: e.target.value })} multiline rows={2} />
            <FormControlLabel
              control={<Checkbox checked={form.isEnabled} onChange={(e) => setForm({ ...form, isEnabled: e.target.checked })} />}
              label="Enabled"
            />
            <PermissionCheckboxGrid
              permissions={permissions}
              selectedIds={form.permissionPublicIds}
              onChange={(ids) => setForm({ ...form, permissionPublicIds: ids })}
            />
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setOpen(false)}>Cancel</Button>
          <Button variant="contained" onClick={() => void save()}>{editing ? 'Update' : 'Create'}</Button>
        </DialogActions>
      </Dialog>
      <Dialog open={cloneOpen} onClose={() => setCloneOpen(false)} fullWidth maxWidth="sm">
        <DialogTitle>Clone Role</DialogTitle>
        <DialogContent>
          <TextField fullWidth label="New Role Name" value={cloneName} onChange={(e) => setCloneName(e.target.value)} sx={{ mt: 1 }} />
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setCloneOpen(false)}>Cancel</Button>
          <Button variant="contained" onClick={() => void cloneRole()}>Clone</Button>
        </DialogActions>
      </Dialog>
      <ConfirmDialog
        open={confirmOpen}
        title="Delete Role"
        message={`Soft-delete role "${selected?.name ?? ''}"?`}
        onCancel={() => setConfirmOpen(false)}
        onConfirm={() => void remove()}
      />
    </>
  );
}
