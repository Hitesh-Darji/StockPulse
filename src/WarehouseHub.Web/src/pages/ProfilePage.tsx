import { zodResolver } from '@hookform/resolvers/zod';
import { Alert, Box, Button, Paper, Stack, Table, TableBody, TableCell, TableHead, TableRow, TextField, Typography } from '@mui/material';
import { useEffect, useState } from 'react';
import { Controller, useForm } from 'react-hook-form';
import { z } from 'zod';
import { apiClient, type ApiResponse } from '../api/client';
import { useAuth } from '../context/AuthContext';
import { messages } from '../config/messages';
import type { ProfileData } from '../types/management';

const profileSchema = z.object({
  firstName: z.string(),
  lastName: z.string(),
  phone: z.string(),
  email: z.string().email(),
});

const passwordSchema = z.object({
  currentPassword: z.string().min(1),
  newPassword: z.string().min(8, 'Minimum 8 characters'),
});

type ProfileForm = z.infer<typeof profileSchema>;
type PasswordForm = z.infer<typeof passwordSchema>;

type SessionRow = {
  publicId: string;
  createdDate: string;
  expiresAt: string;
  ipAddress?: string;
  browser?: string;
  device?: string;
  rememberMe: boolean;
};

export function ProfilePage() {
  const { logoutAll } = useAuth();
  const [profile, setProfile] = useState<ProfileData | null>(null);
  const [sessions, setSessions] = useState<SessionRow[]>([]);
  const [error, setError] = useState('');
  const [message, setMessage] = useState('');

  const profileForm = useForm<ProfileForm>({ resolver: zodResolver(profileSchema) });
  const passwordForm = useForm<PasswordForm>({ resolver: zodResolver(passwordSchema) });

  useEffect(() => {
    void Promise.all([
      apiClient.get<ApiResponse<ProfileData>>('/profile'),
      apiClient.get<ApiResponse<SessionRow[]>>('/auth/sessions'),
    ]).then(([p, s]) => {
      setProfile(p.data.data);
      setSessions(s.data.data);
      profileForm.reset({
        firstName: p.data.data.firstName,
        lastName: p.data.data.lastName,
        phone: p.data.data.phone,
        email: p.data.data.email,
      });
    }).catch(() => setError(messages.loadFailed.profile));
  }, []);

  const onProfileSubmit = async (values: ProfileForm) => {
    try {
      await apiClient.put('/profile', values);
      setMessage('Your profile has been saved successfully.');
    } catch {
      setError('We could not save your profile. Please check the fields and try again.');
    }
  };

  const onPasswordSubmit = async (values: PasswordForm) => {
    try {
      await apiClient.post('/profile/change-password', values);
      setMessage('Your password has been changed successfully.');
      passwordForm.reset();
    } catch {
      setError('Password change failed. Verify your current password and meet the password policy.');
    }
  };

  return (
    <Box sx={{ display: 'grid', gap: 2, gridTemplateColumns: { xs: '1fr', md: '1fr 1fr' } }}>
      <Paper sx={{ p: 2 }}>
        <Typography variant="h5" sx={{ mb: 2 }}>Profile</Typography>
        {error && <Alert severity="warning" sx={{ mb: 2 }}>{error}</Alert>}
        {message && <Alert severity="success" sx={{ mb: 2 }}>{message}</Alert>}
        {profile && <Typography variant="body2" sx={{ mb: 2 }}>Username: {profile.userName} | Roles: {profile.roles.join(', ')}</Typography>}
        {profile && (
          <Stack component="form" spacing={2} onSubmit={profileForm.handleSubmit(onProfileSubmit)}>
            <Controller name="firstName" control={profileForm.control} render={({ field }) => (
              <TextField label="First Name" fullWidth {...field} />
            )} />
            <Controller name="lastName" control={profileForm.control} render={({ field }) => (
              <TextField label="Last Name" fullWidth {...field} />
            )} />
            <Controller name="phone" control={profileForm.control} render={({ field }) => (
              <TextField label="Phone" fullWidth {...field} />
            )} />
            <Controller name="email" control={profileForm.control} render={({ field }) => (
              <TextField label="Email" type="email" fullWidth {...field} />
            )} />
            <Button type="submit" variant="contained">Save Profile</Button>
          </Stack>
        )}
      </Paper>
      <Paper sx={{ p: 2 }}>
        <Typography variant="h6" sx={{ mb: 2 }}>Change Password</Typography>
        <Stack component="form" spacing={2} onSubmit={passwordForm.handleSubmit(onPasswordSubmit)}>
          <Controller name="currentPassword" control={passwordForm.control} render={({ field }) => (
            <TextField label="Current Password" type="password" fullWidth {...field} />
          )} />
          <Controller name="newPassword" control={passwordForm.control} render={({ field }) => (
            <TextField
              label="New Password"
              type="password"
              fullWidth
              {...field}
              error={Boolean(passwordForm.formState.errors.newPassword)}
              helperText={passwordForm.formState.errors.newPassword?.message ?? 'Upper, lower, digit, special required'}
            />
          )} />
          <Button type="submit" variant="outlined">Change Password</Button>
        </Stack>
      </Paper>
      <Paper sx={{ p: 2, gridColumn: { md: '1 / -1' } }}>
        <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 2 }}>
          <Typography variant="h6">Active Sessions</Typography>
          <Button color="error" variant="outlined" onClick={() => void logoutAll()}>Logout All Devices</Button>
        </Box>
        <Table size="small">
          <TableHead>
            <TableRow>
              <TableCell>Started</TableCell>
              <TableCell>Expires</TableCell>
              <TableCell>IP</TableCell>
              <TableCell>Browser</TableCell>
              <TableCell>Device</TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {sessions.map((s) => (
              <TableRow key={s.publicId}>
                <TableCell>{new Date(s.createdDate).toLocaleString()}</TableCell>
                <TableCell>{new Date(s.expiresAt).toLocaleString()}</TableCell>
                <TableCell>{s.ipAddress ?? '—'}</TableCell>
                <TableCell>{s.browser ?? '—'}</TableCell>
                <TableCell>{s.device ?? '—'}</TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </Paper>
    </Box>
  );
}
