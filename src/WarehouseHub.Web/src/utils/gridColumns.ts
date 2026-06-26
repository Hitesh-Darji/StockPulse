import type { GridColumn } from '../components/ui/DataGridPanel';

export type AuditableRow = {
  createdDate?: string;
  createdBy?: string;
};

export function createdOnColumn<T extends AuditableRow>(): GridColumn<T> {
  return {
    id: 'createdDate',
    label: 'Created On',
    render: (r) => (r.createdDate ? new Date(r.createdDate).toLocaleString() : '—'),
  };
}

export function createdByColumn<T extends AuditableRow>(): GridColumn<T> {
  return {
    id: 'createdBy',
    label: 'Created By',
    render: (r) => r.createdBy || '—',
  };
}

export function auditColumns<T extends AuditableRow>(): GridColumn<T>[] {
  return [createdOnColumn<T>(), createdByColumn<T>()];
}
