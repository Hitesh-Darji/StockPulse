import { Alert, Button, Paper, Table, TableBody, TableCell, TableHead, TableRow, TextField, Typography } from '@mui/material';
import { useEffect, useState } from 'react';
import { apiClient, type ApiResponse } from '../api/client';
import { messages } from '../config/messages';
import type { SettingItem } from '../types/management';

export function SettingsPage() {
  const [items, setItems] = useState<SettingItem[]>([]);
  const [edits, setEdits] = useState<Record<string, string>>({});
  const [error, setError] = useState('');
  const [message, setMessage] = useState('');

  const load = () => {
    void apiClient.get<ApiResponse<SettingItem[]>>('/settings')
      .then((response) => {
        setItems(response.data.data);
        const map: Record<string, string> = {};
        response.data.data.forEach((s) => { map[s.publicId] = s.value; });
        setEdits(map);
      })
      .catch(() => setError(messages.loadFailed.settings));
  };

  useEffect(() => { load(); }, []);

  const save = async (publicId: string) => {
    try {
      await apiClient.put(`/settings/${publicId}`, { value: edits[publicId] });
      setMessage('Setting saved successfully.');
      load();
    } catch {
      setError('We could not save this setting. Please try again.');
    }
  };

  return (
    <Paper sx={{ p: 2 }}>
      <Typography variant="h5" sx={{ mb: 2 }}>Settings</Typography>
      {error && <Alert severity="warning" sx={{ mb: 2 }}>{error}</Alert>}
      {message && <Alert severity="success" sx={{ mb: 2 }}>{message}</Alert>}
      <Table size="small">
        <TableHead><TableRow><TableCell>Category</TableCell><TableCell>Key</TableCell><TableCell>Description</TableCell><TableCell>Value</TableCell><TableCell /></TableRow></TableHead>
        <TableBody>
          {items.map((x) => (
            <TableRow key={x.publicId}>
              <TableCell>{x.category}</TableCell><TableCell>{x.key}</TableCell><TableCell>{x.description}</TableCell>
              <TableCell>
                <TextField size="small" value={edits[x.publicId] ?? ''} onChange={(e) => setEdits({ ...edits, [x.publicId]: e.target.value })} />
              </TableCell>
              <TableCell><Button size="small" variant="outlined" onClick={() => void save(x.publicId)}>Save</Button></TableCell>
            </TableRow>
          ))}
        </TableBody>
      </Table>
    </Paper>
  );
}
