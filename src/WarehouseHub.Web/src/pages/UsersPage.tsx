import {
  Button,
  Checkbox,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  FormControlLabel,
  Stack,
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableRow,
  TextField,
} from '@mui/material';
import HistoryIcon from '@mui/icons-material/History';
import LockIcon from '@mui/icons-material/Lock';
import LockOpenIcon from '@mui/icons-material/LockOpen';
import VpnKeyIcon from '@mui/icons-material/VpnKey';
import { useEffect, useMemo, useState } from 'react';
import { apiClient } from '../api/client';
import { ConfirmDialog } from '../components/ui/ConfirmDialog';
import { DataGridPanel, type GridColumn } from '../components/ui/DataGridPanel';
import { RoleCheckboxList } from '../components/ui/RoleCheckboxList';
import { StatusChip } from '../components/ui/StatusChip';
import { useAuth } from '../context/AuthContext';
import { useSnackbar } from '../context/SnackbarContext';
import { usePagedList } from '../hooks/usePagedList';
import type { RoleItem, UserItem } from '../types/management';
import { getApiErrorMessage } from '../utils/apiError';
import { exportToCsv } from '../utils/exportCsv';
import { auditColumns } from '../utils/gridColumns';

type FormState = {
  userName: string;
  email: string;
  password: string;
  firstName: string;
  lastName: string;
  phone: string;
  isActive: boolean;
  rolePublicIds: string[];
};

type LoginHistoryRow = {
  createdDate: string;
  isSuccess: boolean;
  ipAddress?: string;
  browser?: string;
  device?: string;
};

const empty: FormState = {
  userName: '',
  email: '',
  password: '',
  firstName: '',
  lastName: '',
  phone: '',
  isActive: true,
  rolePublicIds: [],
};

export function UsersPage() {
  const { showSuccess, showError } = useSnackbar();
  const { hasPermission } = useAuth();
  const [search, setSearch] = useState('');
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [open, setOpen] = useState(false);
  const [historyOpen, setHistoryOpen] = useState(false);
  const [resetOpen, setResetOpen] = useState(false);
  const [newPassword, setNewPassword] = useState('');
  const [history, setHistory] = useState<LoginHistoryRow[]>([]);
  const [editing, setEditing] = useState(false);
  const [confirmOpen, setConfirmOpen] = useState(false);
  const [form, setForm] = useState<FormState>(empty);
  const [roles, setRoles] = useState<RoleItem[]>([]);
  const { items, error, loading, reload, page, setPage, pageSize, setPageSize, totalCount } = usePagedList<UserItem>('/users', search);

  const selected = useMemo(() => items.find((x) => x.publicId === selectedId) ?? null, [items, selectedId]);

  useEffect(() => {
    void apiClient.get('/roles?pageNumber=1&pageSize=100').then((r) => setRoles(r.data.data.items));
  }, []);

  const columns: GridColumn<UserItem>[] = [
    { id: 'userName', label: 'Username' },
    { id: 'email', label: 'Email' },
    { id: 'roles', label: 'Roles', render: (r) => (r.roles?.length ? r.roles.join(', ') : '—') },
    { id: 'isActive', label: 'Active', render: (r) => <StatusChip label={r.isActive ? 'Active' : 'Inactive'} /> },
    { id: 'isLocked', label: 'Locked', render: (r) => <StatusChip label={r.isLocked ? 'Yes' : 'No'} /> },
    ...auditColumns<UserItem>(),
  ];

  const openCreate = () => {
    setEditing(false);
    setForm(empty);
    setOpen(true);
  };

  const openEdit = async () => {
    if (!selected) return;
    try {
      const roleRes = await apiClient.get(`/users/${selected.publicId}/roles`);
      const userRoles: { publicId: string }[] = roleRes.data.data;
      setEditing(true);
      setForm({
        userName: selected.userName,
        email: selected.email,
        password: '',
        firstName: selected.firstName ?? '',
        lastName: selected.lastName ?? '',
        phone: '',
        isActive: selected.isActive,
        rolePublicIds: userRoles.map((r) => String(r.publicId)),
      });
      setOpen(true);
    } catch (err) {
      showError(getApiErrorMessage(err));
    }
  };

  const save = async () => {
    try {
      if (editing && selectedId) {
        await apiClient.put(`/users/${selectedId}`, {
          email: form.email,
          firstName: form.firstName,
          lastName: form.lastName,
          phone: form.phone,
          isActive: form.isActive,
          rolePublicIds: form.rolePublicIds,
        });
        showSuccess('User updated.');
      } else {
        await apiClient.post('/users', {
          userName: form.userName,
          email: form.email,
          password: form.password,
          firstName: form.firstName,
          lastName: form.lastName,
          phone: form.phone,
          rolePublicIds: form.rolePublicIds,
        });
        showSuccess('User created.');
      }
      setOpen(false);
      setSelectedId(null);
      void reload();
    } catch (err) {
      showError(getApiErrorMessage(err));
    }
  };

  const userAction = async (action: string, successMsg: string) => {
    if (!selectedId) return;
    try {
      await apiClient.post(`/users/${selectedId}/${action}`);
      showSuccess(successMsg);
      void reload();
    } catch (err) {
      showError(getApiErrorMessage(err));
    }
  };

  const showLoginHistory = async () => {
    if (!selectedId) return;
    try {
      const res = await apiClient.get(`/users/${selectedId}/login-history`);
      setHistory(res.data.data);
      setHistoryOpen(true);
    } catch (err) {
      showError(getApiErrorMessage(err));
    }
  };

  const resetPassword = async () => {
    if (!selectedId) return;
    try {
      await apiClient.post(`/users/${selectedId}/reset-password`, { newPassword });
      showSuccess('Password reset.');
      setResetOpen(false);
      setNewPassword('');
    } catch (err) {
      showError(getApiErrorMessage(err));
    }
  };

  const remove = async () => {
    if (!selectedId) return;
    try {
      await apiClient.delete(`/users/${selectedId}`);
      showSuccess('User deleted.');
      setSelectedId(null);
      setConfirmOpen(false);
      void reload();
    } catch (err) {
      showError(getApiErrorMessage(err));
      setConfirmOpen(false);
    }
  };

  const canEdit = hasPermission('Users.Edit');

  return (
    <>
      <DataGridPanel
        title="Users"
        subtitle="User accounts, roles and access control"
        columns={columns}
        rows={items}
        loading={loading}
        error={error}
        search={search}
        onSearchChange={setSearch}
        selectedId={selectedId}
        onSelect={setSelectedId}
        onAdd={hasPermission('Users.Create') ? openCreate : undefined}
        onEdit={canEdit ? () => void openEdit() : undefined}
        onDelete={hasPermission('Users.Delete') ? () => setConfirmOpen(true) : undefined}
        onExport={() => exportToCsv('users', columns, items)}
        addLabel="Add User"
        page={page}
        pageSize={pageSize}
        totalCount={totalCount}
        onPageChange={setPage}
        onPageSizeChange={setPageSize}
        extraActions={
          selected && canEdit ? (
            <>
              <Button size="small" variant="outlined" onClick={() => void userAction(selected.isActive ? 'deactivate' : 'activate', selected.isActive ? 'User deactivated.' : 'User activated.')}>
                {selected.isActive ? 'Deactivate' : 'Activate'}
              </Button>
              <Button size="small" variant="outlined" startIcon={selected.isLocked ? <LockOpenIcon /> : <LockIcon />} onClick={() => void userAction(selected.isLocked ? 'unlock' : 'lock', selected.isLocked ? 'User unlocked.' : 'User locked.')}>
                {selected.isLocked ? 'Unlock' : 'Lock'}
              </Button>
              <Button size="small" variant="outlined" startIcon={<VpnKeyIcon />} onClick={() => setResetOpen(true)}>Reset Password</Button>
              <Button size="small" variant="outlined" startIcon={<HistoryIcon />} onClick={() => void showLoginHistory()}>Login History</Button>
            </>
          ) : undefined
        }
      />
      <Dialog open={open} onClose={() => setOpen(false)} fullWidth maxWidth="sm">
        <DialogTitle>{editing ? 'Edit User' : 'Add User'}</DialogTitle>
        <DialogContent>
          <Stack spacing={2} sx={{ mt: 1 }}>
            <TextField label="Username" value={form.userName} disabled={editing} onChange={(e) => setForm({ ...form, userName: e.target.value })} />
            <TextField label="Email" value={form.email} onChange={(e) => setForm({ ...form, email: e.target.value })} />
            {!editing && (
              <TextField label="Password" type="password" value={form.password} onChange={(e) => setForm({ ...form, password: e.target.value })} helperText="Min 8 chars, upper, lower, digit, special" />
            )}
            <TextField label="First Name" value={form.firstName} onChange={(e) => setForm({ ...form, firstName: e.target.value })} />
            <TextField label="Last Name" value={form.lastName} onChange={(e) => setForm({ ...form, lastName: e.target.value })} />
            <TextField label="Phone" value={form.phone} onChange={(e) => setForm({ ...form, phone: e.target.value })} />
            <RoleCheckboxList roles={roles} selectedIds={form.rolePublicIds} onChange={(ids) => setForm({ ...form, rolePublicIds: ids })} />
            <FormControlLabel control={<Checkbox checked={form.isActive} onChange={(e) => setForm({ ...form, isActive: e.target.checked })} />} label="Active" />
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setOpen(false)}>Cancel</Button>
          <Button variant="contained" onClick={() => void save()}>{editing ? 'Update' : 'Create'}</Button>
        </DialogActions>
      </Dialog>
      <Dialog open={historyOpen} onClose={() => setHistoryOpen(false)} fullWidth maxWidth="md">
        <DialogTitle>Login History — {selected?.userName}</DialogTitle>
        <DialogContent>
          <Table size="small">
            <TableHead>
              <TableRow>
                <TableCell>Date</TableCell>
                <TableCell>Success</TableCell>
                <TableCell>IP</TableCell>
                <TableCell>Browser</TableCell>
                <TableCell>Device</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {history.map((h, i) => (
                <TableRow key={i}>
                  <TableCell>{new Date(h.createdDate).toLocaleString()}</TableCell>
                  <TableCell>{h.isSuccess ? 'Yes' : 'No'}</TableCell>
                  <TableCell>{h.ipAddress ?? '—'}</TableCell>
                  <TableCell>{h.browser ?? '—'}</TableCell>
                  <TableCell>{h.device ?? '—'}</TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </DialogContent>
        <DialogActions><Button onClick={() => setHistoryOpen(false)}>Close</Button></DialogActions>
      </Dialog>
      <Dialog open={resetOpen} onClose={() => setResetOpen(false)} fullWidth maxWidth="xs">
        <DialogTitle>Reset Password</DialogTitle>
        <DialogContent>
          <TextField fullWidth type="password" label="New Password" value={newPassword} onChange={(e) => setNewPassword(e.target.value)} sx={{ mt: 1 }} />
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setResetOpen(false)}>Cancel</Button>
          <Button variant="contained" onClick={() => void resetPassword()}>Reset</Button>
        </DialogActions>
      </Dialog>
      <ConfirmDialog open={confirmOpen} title="Delete User" message={`Soft-delete user "${selected?.userName ?? ''}"?`} onCancel={() => setConfirmOpen(false)} onConfirm={() => void remove()} />
    </>
  );
}
