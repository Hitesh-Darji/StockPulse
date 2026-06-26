import { Alert, Box, Button, Paper, Stack, TextField, Typography } from '@mui/material';
import { useState } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';
import { apiClient } from '../api/client';

export function ResetPasswordPage() {
  const [params] = useSearchParams();
  const navigate = useNavigate();
  const [token, setToken] = useState(params.get('token') ?? '');
  const [newPassword, setNewPassword] = useState('');
  const [message, setMessage] = useState('');
  const [error, setError] = useState('');

  const submit = async () => {
    try {
      await apiClient.post('/auth/reset-password', { token, newPassword });
      setMessage('Password reset successfully. You can sign in now.');
      setTimeout(() => navigate('/login'), 2000);
    } catch {
      setError('Reset failed. Check token and password policy.');
    }
  };

  return (
    <Box sx={{ minHeight: '100vh', display: 'grid', placeItems: 'center', p: 3 }}>
      <Paper sx={{ p: 4, width: '100%', maxWidth: 420 }}>
        <Typography variant="h5" sx={{ mb: 2, fontWeight: 800 }}>Reset Password</Typography>
        {error && <Alert severity="error" sx={{ mb: 2 }}>{error}</Alert>}
        {message && <Alert severity="success" sx={{ mb: 2 }}>{message}</Alert>}
        <Stack spacing={2}>
          <TextField label="Reset Token" value={token} onChange={(e) => setToken(e.target.value)} />
          <TextField label="New Password" type="password" value={newPassword} onChange={(e) => setNewPassword(e.target.value)} helperText="Min 8 chars, upper, lower, digit, special" />
          <Button variant="contained" onClick={() => void submit()}>Reset Password</Button>
          <Button component={Link} to="/login">Back to Login</Button>
        </Stack>
      </Paper>
    </Box>
  );
}
