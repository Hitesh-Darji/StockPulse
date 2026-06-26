import { zodResolver } from '@hookform/resolvers/zod';
import { Alert, Box, Button, Paper, Stack, TextField, Typography } from '@mui/material';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { Link } from 'react-router-dom';
import { z } from 'zod';
import { apiClient, type ApiResponse } from '../api/client';
import { PageBackground } from '../components/ui/PageBackground';
import { getApiErrorMessage } from '../utils/apiError';

const schema = z.object({
  emailOrUserName: z.string().trim().min(1, 'Email or username is required'),
});

type FormValues = z.infer<typeof schema>;

export function ForgotPasswordPage() {
  const [message, setMessage] = useState('');
  const [resetToken, setResetToken] = useState('');
  const [error, setError] = useState('');
  const { register, handleSubmit, formState: { errors, isSubmitting } } = useForm<FormValues>({
    resolver: zodResolver(schema),
    defaultValues: { emailOrUserName: '' },
  });

  const onSubmit = async (values: FormValues) => {
    setError('');
    setMessage('');
    try {
      const res = await apiClient.post<ApiResponse<{ resetToken?: string }>>('/auth/forgot-password', values);
      setMessage(res.data.message);
      if (res.data.data?.resetToken) {
        setResetToken(res.data.data.resetToken);
      }
    } catch (err) {
      setError(getApiErrorMessage(err, 'Request failed.'));
    }
  };

  return (
    <PageBackground variant="auth">
      <Box sx={{ minHeight: '100vh', display: 'grid', placeItems: 'center', p: 3 }}>
        <Paper elevation={0} sx={{ p: 4, width: '100%', maxWidth: 420, borderRadius: 3 }}>
          <Typography variant="h5" sx={{ mb: 2, fontWeight: 800 }}>Forgot Password</Typography>
          {error && <Alert severity="error" sx={{ mb: 2 }}>{error}</Alert>}
          {message && <Alert severity="info" sx={{ mb: 2 }}>{message}</Alert>}
          {resetToken && (
            <Alert severity="success" sx={{ mb: 2 }}>
              Demo reset token: <strong>{resetToken}</strong> — use on <Link to={`/reset-password?token=${resetToken}`}>Reset Password</Link>
            </Alert>
          )}
          <Stack component="form" spacing={2} onSubmit={handleSubmit(onSubmit)} noValidate>
            <TextField label="Email or Username" required {...register('emailOrUserName')}
              error={Boolean(errors.emailOrUserName)} helperText={errors.emailOrUserName?.message} />
            <Button type="submit" variant="contained" disabled={isSubmitting}>
              {isSubmitting ? 'Sending…' : 'Request Reset'}
            </Button>
            <Button component={Link} to="/login">Back to Login</Button>
          </Stack>
        </Paper>
      </Box>
    </PageBackground>
  );
}
