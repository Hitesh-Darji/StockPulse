import { Alert, Button, Chip, List, ListItem, ListItemText, Paper, TablePagination, Typography } from '@mui/material';
import { useEffect, useState } from 'react';
import { apiClient, type ApiResponse } from '../api/client';
import { PageHeader } from '../components/ui/PageHeader';
import { messages } from '../config/messages';
import { usePagedList } from '../hooks/usePagedList';
import type { NotificationItem } from '../types/management';

export function NotificationsPage() {
  const [unread, setUnread] = useState(0);
  const { items, error, loading, reload, page, setPage, pageSize, setPageSize, totalCount } =
    usePagedList<NotificationItem>('/notifications', '');

  const loadUnread = () => {
    void apiClient.get<ApiResponse<{ count: number }>>('/notifications/unread-count')
      .then((r) => setUnread(r.data.data.count))
      .catch(() => setUnread(0));
  };

  useEffect(() => { loadUnread(); }, [items]);

  const markRead = async (publicId: string) => {
    await apiClient.post(`/notifications/${publicId}/read`);
    void reload();
    loadUnread();
  };

  return (
    <Paper sx={{ p: 2 }}>
      <PageHeader
        title="Notifications"
        subtitle={unread > 0 ? `${unread} unread alert(s) need your attention` : 'You are all caught up — no new alerts'}
        breadcrumb="Notifications"
      />
      {error && <Alert severity="warning" sx={{ mb: 2 }}>{error}</Alert>}
      {items.length === 0 && !loading && (
        <Typography color="text.secondary" sx={{ py: 3, textAlign: 'center' }}>
          {messages.empty.notifications}
        </Typography>
      )}
      <List>
        {items.map((x) => (
          <ListItem key={x.publicId} divider secondaryAction={
            !x.isRead ? <Button size="small" onClick={() => void markRead(x.publicId)}>Mark Read</Button> : null
          }>
            <ListItemText
              primary={<>{x.title} {!x.isRead && <Chip label="New" color="primary" size="small" sx={{ ml: 1 }} />}</>}
              secondary={`${x.module} — ${x.message} — Created by ${x.createdBy ?? 'system'} on ${new Date(x.createdDate).toLocaleString()}`}
            />
          </ListItem>
        ))}
      </List>
      <TablePagination
        component="div"
        count={totalCount}
        page={page}
        onPageChange={(_, p) => setPage(p)}
        rowsPerPage={pageSize}
        onRowsPerPageChange={(e) => setPageSize(parseInt(e.target.value, 10))}
        rowsPerPageOptions={[10, 25, 50]}
      />
      <Typography variant="caption" color="text.secondary">
        {loading ? 'Loading…' : `${totalCount} notification(s)`}
      </Typography>
    </Paper>
  );
}
