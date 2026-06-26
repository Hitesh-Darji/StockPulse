import { useState } from 'react';
import { DataGridPanel, type GridColumn } from '../components/ui/DataGridPanel';
import { usePagedList } from '../hooks/usePagedList';
import type { PermissionItem } from '../types/management';
import { auditColumns } from '../utils/gridColumns';

export function PermissionsPage() {
  const [search, setSearch] = useState('');
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const { items, error, loading, page, setPage, pageSize, setPageSize, totalCount } = usePagedList<PermissionItem>('/permissions', search);

  const columns: GridColumn<PermissionItem>[] = [
    { id: 'module', label: 'Module' },
    { id: 'action', label: 'Action' },
    { id: 'code', label: 'Code' },
    ...auditColumns<PermissionItem>(),
  ];

  return (
    <DataGridPanel title="Permissions" subtitle="Module and action permission catalog" columns={columns} rows={items} error={error} loading={loading}
      search={search} onSearchChange={setSearch} selectedId={selectedId} onSelect={setSelectedId}
      page={page}
      pageSize={pageSize}
      totalCount={totalCount}
      onPageChange={setPage}
      onPageSizeChange={setPageSize} />
  );
}
