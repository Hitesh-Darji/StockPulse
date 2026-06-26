import { Chip } from '@mui/material';

const map: Record<string, 'success' | 'warning' | 'info' | 'error' | 'default'> = {
  Active: 'success',
  OK: 'success',
  Completed: 'success',
  Approved: 'info',
  Pending: 'warning',
  'Low Stock': 'warning',
  Draft: 'default',
  Cancelled: 'error',
  Inactive: 'default',
  Disabled: 'default',
  Yes: 'warning',
  No: 'success',
};

export function StatusChip({ label }: { label: string }) {
  return <Chip label={label} size="small" color={map[label] ?? 'default'} variant="outlined" />;
}
