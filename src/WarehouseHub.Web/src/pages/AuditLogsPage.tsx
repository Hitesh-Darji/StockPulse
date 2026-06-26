import { Alert, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TablePagination, TableRow, Typography } from '@mui/material';
import { PageHeader } from '../components/ui/PageHeader';
import { usePagedList } from '../hooks/usePagedList';
import type { AuditLogItem } from '../types/management';

export function AuditLogsPage() {
  const { items, error, loading, page, setPage, pageSize, setPageSize, totalCount } = usePagedList<AuditLogItem>('/audit-logs', '');

  return (
    <Paper sx={{ p: 2 }}>
      <PageHeader title="Audit Logs" subtitle="System activity and change history" breadcrumb="Audit Logs" />
      {error && <Alert severity="warning" sx={{ mb: 2 }}>{error}</Alert>}
      <TableContainer>
        <Table size="small">
          <TableHead>
            <TableRow>
              <TableCell>Created On</TableCell>
              <TableCell>Created By</TableCell>
              <TableCell>Module</TableCell>
              <TableCell>Action</TableCell>
              <TableCell>IP</TableCell>
              <TableCell>Correlation</TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {items.map((x) => (
              <TableRow key={x.publicId}>
                <TableCell>{new Date(x.createdDate).toLocaleString()}</TableCell>
                <TableCell>{x.createdBy || x.userName}</TableCell>
                <TableCell>{x.module}</TableCell>
                <TableCell>{x.action}</TableCell>
                <TableCell>{x.ipAddress}</TableCell>
                <TableCell sx={{ maxWidth: 120, overflow: 'hidden', textOverflow: 'ellipsis' }}>{x.correlationId}</TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </TableContainer>
      <TablePagination
        component="div"
        count={totalCount}
        page={page}
        onPageChange={(_, p) => setPage(p)}
        rowsPerPage={pageSize}
        onRowsPerPageChange={(e) => setPageSize(parseInt(e.target.value, 10))}
        rowsPerPageOptions={[10, 25, 50, 100]}
      />
      <Typography variant="caption" color="text.secondary">
        {loading ? 'Loading…' : `${totalCount} record(s)`}
      </Typography>
    </Paper>
  );
}
