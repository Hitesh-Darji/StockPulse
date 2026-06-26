import {
  Alert,
  Box,
  Checkbox,
  LinearProgress,
  Paper,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TablePagination,
  TableRow,
  Typography,
} from '@mui/material';
import type { ReactNode } from 'react';
import { messages } from '../../config/messages';
import { DataToolbar } from './DataToolbar';
import { PageHeader } from './PageHeader';

export type GridColumn<T> = {
  id: string;
  label: string;
  align?: 'left' | 'right' | 'center';
  render?: (row: T) => ReactNode;
  /** Plain-text value for CSV export when `render` returns JSX */
  exportValue?: (row: T) => string | number | boolean | null | undefined;
};

type DataGridPanelProps<T extends { publicId: string }> = {
  title: string;
  subtitle?: string;
  /** Hide the built-in page header when the parent already renders one */
  hideHeader?: boolean;
  columns: GridColumn<T>[];
  rows: T[];
  loading?: boolean;
  error?: string;
  search: string;
  onSearchChange: (v: string) => void;
  selectedId: string | null;
  onSelect: (id: string | null) => void;
  onAdd?: () => void;
  onEdit?: () => void;
  onDelete?: () => void;
  onExport?: () => void;
  addLabel?: string;
  page?: number;
  pageSize?: number;
  totalCount?: number;
  onPageChange?: (page: number) => void;
  onPageSizeChange?: (size: number) => void;
  extraActions?: ReactNode;
};

export function DataGridPanel<T extends { publicId: string }>({
  title,
  subtitle,
  hideHeader,
  columns,
  rows,
  loading,
  error,
  search,
  onSearchChange,
  selectedId,
  onSelect,
  onAdd,
  onEdit,
  onDelete,
  onExport,
  addLabel,
  page = 0,
  pageSize = 50,
  totalCount = 0,
  onPageChange,
  onPageSizeChange,
  extraActions,
}: DataGridPanelProps<T>) {
  return (
    <Box>
      {!hideHeader && <PageHeader title={title} subtitle={subtitle} breadcrumb={title} />}
      <Paper elevation={0} sx={{ p: 2.5 }}>
        {error && <Alert severity="error" sx={{ mb: 2 }}>{error}</Alert>}
        {loading && <LinearProgress sx={{ mb: 2 }} />}
        <DataToolbar
          search={search}
          onSearchChange={onSearchChange}
          onAdd={onAdd}
          onEdit={onEdit}
          onDelete={onDelete}
          onExport={onExport}
          addLabel={addLabel}
          disableEdit={!selectedId}
          disableDelete={!selectedId}
          extraActions={extraActions}
        />
        <TableContainer>
          <Table size="small">
            <TableHead>
              <TableRow>
                <TableCell padding="checkbox" />
                {columns.map((c) => (
                  <TableCell key={c.id} align={c.align ?? 'left'}>{c.label}</TableCell>
                ))}
              </TableRow>
            </TableHead>
            <TableBody>
              {rows.length === 0 ? (
                <TableRow>
                  <TableCell colSpan={columns.length + 1} align="center" sx={{ py: 6 }}>
                    <Typography color="text.secondary">{messages.empty.list}</Typography>
                  </TableCell>
                </TableRow>
              ) : rows.map((row) => {
                const selected = selectedId === row.publicId;
                return (
                  <TableRow
                    key={row.publicId}
                    hover
                    selected={selected}
                    onClick={() => onSelect(selected ? null : row.publicId)}
                    sx={{ cursor: 'pointer' }}
                  >
                    <TableCell padding="checkbox" onClick={(e) => e.stopPropagation()}>
                      <Checkbox
                        checked={selected}
                        size="small"
                        onChange={() => onSelect(selected ? null : row.publicId)}
                      />
                    </TableCell>
                    {columns.map((c) => (
                      <TableCell key={c.id} align={c.align ?? 'left'}>
                        {c.render ? c.render(row) : (row as Record<string, unknown>)[c.id] as ReactNode}
                      </TableCell>
                    ))}
                  </TableRow>
                );
              })}
            </TableBody>
          </Table>
        </TableContainer>
        {onPageChange && (
          <TablePagination
            component="div"
            count={totalCount}
            page={page}
            onPageChange={(_, p) => onPageChange(p)}
            rowsPerPage={pageSize}
            onRowsPerPageChange={(e) => onPageSizeChange?.(parseInt(e.target.value, 10))}
            rowsPerPageOptions={[10, 25, 50, 100]}
          />
        )}
        <Typography variant="caption" color="text.secondary" sx={{ mt: 1, display: 'block' }}>
          {totalCount || rows.length} record(s) · {messages.hints.gridSelect}
        </Typography>
      </Paper>
    </Box>
  );
}
