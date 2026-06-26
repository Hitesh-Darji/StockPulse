import { Box, Paper, Typography } from '@mui/material';
import type { ReactNode } from 'react';

type StatCardProps = {
  title: string;
  value: string | number;
  icon: ReactNode;
  accent: string;
};

export function StatCard({ title, value, icon, accent }: StatCardProps) {
  return (
    <Paper
      elevation={0}
      sx={{
        p: 2.5,
        display: 'flex',
        alignItems: 'center',
        gap: 2,
        background: (t) => t.palette.mode === 'dark'
          ? `linear-gradient(135deg, ${accent}22, transparent)`
          : `linear-gradient(135deg, ${accent}14, #ffffff)`,
      }}
    >
      <Box
        sx={{
          width: 48,
          height: 48,
          borderRadius: 2,
          display: 'grid',
          placeItems: 'center',
          bgcolor: `${accent}22`,
          color: accent,
        }}
      >
        {icon}
      </Box>
      <Box>
        <Typography variant="body2" color="text.secondary">{title}</Typography>
        <Typography variant="h5" sx={{ fontWeight: 800 }}>{value}</Typography>
      </Box>
    </Paper>
  );
}
