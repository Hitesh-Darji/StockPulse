import { zodResolver } from '@hookform/resolvers/zod';
import AssessmentOutlinedIcon from '@mui/icons-material/AssessmentOutlined';
import LocalShippingOutlinedIcon from '@mui/icons-material/LocalShippingOutlined';
import Inventory2OutlinedIcon from '@mui/icons-material/Inventory2Outlined';
import SecurityOutlinedIcon from '@mui/icons-material/SecurityOutlined';
import SwapHorizOutlinedIcon from '@mui/icons-material/SwapHorizOutlined';
import TrendingUpOutlinedIcon from '@mui/icons-material/TrendingUpOutlined';
import { Alert, Box, Button, Checkbox, FormControlLabel, Paper, Stack, TextField, Typography } from '@mui/material';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { Link, useNavigate } from 'react-router-dom';
import { z } from 'zod';
import { apiClient, type ApiResponse } from '../api/client';
import { PageBackground } from '../components/ui/PageBackground';
import { WarehouseWatermark } from '../components/ui/WarehouseWatermark';
import { APP_NAME, APP_TAGLINE } from '../config/brand';
import { useAuth } from '../context/AuthContext';
import { getApiErrorMessage } from '../utils/apiError';

const loginSchema = z.object({
  userName: z.string().trim().min(1, 'Username is required'),
  password: z.string().min(1, 'Password is required'),
  rememberMe: z.boolean(),
});

type LoginForm = z.infer<typeof loginSchema>;

const SYSTEM_BENEFITS = [
  { icon: <Inventory2OutlinedIcon />, text: 'Real-time stock visibility across all locations' },
  { icon: <LocalShippingOutlinedIcon />, text: 'End-to-end PO → receipt → inventory workflows' },
  { icon: <SwapHorizOutlinedIcon />, text: 'Transfers, adjustments, and full movement audit trail' },
  { icon: <SecurityOutlinedIcon />, text: 'Role-based access, alerts, and operations dashboards' },
];

export function LoginPage() {
  const { login } = useAuth();
  const navigate = useNavigate();
  const [error, setError] = useState('');
  const { register, handleSubmit, formState: { errors, isSubmitting } } = useForm<LoginForm>({
    resolver: zodResolver(loginSchema),
    defaultValues: { rememberMe: true, userName: '', password: '' },
  });

  const onSubmit = async (values: LoginForm) => {
    setError('');
    try {
      const response = await apiClient.post<ApiResponse<{ accessToken: string; refreshToken: string; passwordExpired?: boolean }>>('/auth/login', values);
      login(response.data.data.accessToken, response.data.data.refreshToken);
      navigate('/', { replace: true });
    } catch (err) {
      setError(getApiErrorMessage(err, 'Invalid credentials or API unavailable.'));
    }
  };

  return (
    <PageBackground variant="auth">
      <Box sx={{ minHeight: '100vh', display: 'grid', gridTemplateColumns: { xs: '1fr', md: '1.1fr 1fr' } }}>
        <Box
          sx={{
            display: { xs: 'none', md: 'flex' },
            flexDirection: 'column',
            justifyContent: 'space-between',
            p: 6,
            pb: 4,
            color: '#fff',
            position: 'relative',
            overflow: 'hidden',
            background: 'linear-gradient(145deg, #0f766e 0%, #134e4a 40%, #1c1917 100%)',
          }}
        >
          <Box sx={{ position: 'relative', zIndex: 1, pt: 4 }}>
            <Box sx={{ display: 'flex', alignItems: 'center', gap: 1.5, mb: 2 }}>
              <Box sx={{ width: 52, height: 52, borderRadius: 2.5, background: 'linear-gradient(135deg, #5eead4, #0d9488)', display: 'grid', placeItems: 'center' }}>
                <TrendingUpOutlinedIcon sx={{ fontSize: 30, color: '#134e4a' }} />
              </Box>
              <Typography variant="overline" sx={{ letterSpacing: 2, opacity: 0.85 }}>Enterprise OMS</Typography>
            </Box>
            <Typography variant="h3" sx={{ fontWeight: 800, mb: 1 }}>{APP_NAME}</Typography>
            <Typography sx={{ opacity: 0.92, maxWidth: 420, mb: 4, lineHeight: 1.7 }}>
              {APP_TAGLINE} — procurement, inventory control, transfers, and live stock insights.
            </Typography>
            <Stack spacing={2}>
              {SYSTEM_BENEFITS.map((item) => (
                <Box key={item.text} sx={{ display: 'flex', alignItems: 'center', gap: 1.5, opacity: 0.9 }}>
                  <Box sx={{ color: '#fbbf24' }}>{item.icon}</Box>
                  <Typography variant="body2">{item.text}</Typography>
                </Box>
              ))}
            </Stack>
          </Box>
          <Box sx={{ position: 'relative', zIndex: 1, display: 'flex', justifyContent: 'center', mt: 4, opacity: 0.35, color: '#5eead4' }}>
            <WarehouseWatermark opacity={1} size={300} />
          </Box>
        </Box>

        <Box
          sx={{
            display: 'flex',
            flexDirection: 'column',
            justifyContent: 'center',
            alignItems: 'center',
            p: 3,
            pb: { xs: 6, md: 8 },
            position: 'relative',
            minHeight: { xs: '100vh', md: 'auto' },
            bgcolor: (t) => `${t.palette.background.default}99`,
          }}
        >
          <Paper
            elevation={0}
            sx={{
              p: 4,
              width: '100%',
              maxWidth: 420,
              borderRadius: 3,
              position: 'relative',
              zIndex: 2,
              bgcolor: (t) => `${t.palette.background.paper}ee`,
              backdropFilter: 'blur(12px)',
              border: 1,
              borderColor: 'divider',
              mb: { xs: 2, md: 4 },
            }}
          >
            <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, mb: 0.5 }}>
              <AssessmentOutlinedIcon color="primary" fontSize="small" />
              <Typography variant="h5" sx={{ fontWeight: 800 }}>Welcome back</Typography>
            </Box>
            <Typography color="text.secondary" sx={{ mb: 3 }}>Sign in to your StockPulse account</Typography>
            {error && <Alert severity="error" sx={{ mb: 2 }}>{error}</Alert>}
            <Stack component="form" spacing={2.5} onSubmit={handleSubmit(onSubmit)} noValidate>
              <TextField
                label="Username"
                required
                autoComplete="username"
                {...register('userName')}
                error={Boolean(errors.userName)}
                helperText={errors.userName?.message}
              />
              <TextField
                label="Password"
                type="password"
                required
                autoComplete="current-password"
                {...register('password')}
                error={Boolean(errors.password)}
                helperText={errors.password?.message}
              />
              <FormControlLabel control={<Checkbox defaultChecked {...register('rememberMe')} />} label="Remember me" />
              <Button type="submit" variant="contained" size="large" disabled={isSubmitting}>
                {isSubmitting ? 'Signing in…' : 'Sign In'}
              </Button>
              <Button component={Link} to="/forgot-password" size="small">Forgot password?</Button>
            </Stack>
            <Typography variant="caption" color="text.secondary" sx={{ mt: 2.5, display: 'block', lineHeight: 1.6 }}>
              Demo: superadmin, admin, whmanager, inventory, purchase — passwords end with @123 (e.g. Admin@123)
            </Typography>
          </Paper>

          <Box
            sx={{
              position: 'relative',
              zIndex: 1,
              display: 'flex',
              justifyContent: 'center',
              width: '100%',
              maxWidth: 520,
              mt: 'auto',
              color: 'primary.main',
              pointerEvents: 'none',
            }}
          >
            <WarehouseWatermark opacity={0.42} size={380} />
          </Box>
        </Box>
      </Box>
    </PageBackground>
  );
}
