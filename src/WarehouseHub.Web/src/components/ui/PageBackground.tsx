import { Box, type SxProps, type Theme } from '@mui/material';
import type { ReactNode } from 'react';
import { WarehouseWatermark } from './WarehouseWatermark';

type PageBackgroundProps = {
  children: ReactNode;
  sx?: SxProps<Theme>;
  variant?: 'auth' | 'app';
};

export function PageBackground({ children, sx, variant = 'app' }: PageBackgroundProps) {
  const isAuth = variant === 'auth';

  return (
    <Box
      sx={{
        position: 'relative',
        minHeight: isAuth ? '100vh' : '100%',
        isolation: 'isolate',
        overflow: 'hidden',
        bgcolor: isAuth ? 'background.default' : undefined,
        ...sx,
      }}
    >
      <Box
        aria-hidden
        sx={{
          position: 'absolute',
          inset: 0,
          pointerEvents: 'none',
          zIndex: 0,
          background: (t) => isAuth
            ? `linear-gradient(135deg, ${t.palette.primary.main}22 0%, ${t.palette.background.default} 35%, ${t.palette.secondary.main}18 70%, ${t.palette.primary.dark}14 100%)`
            : `linear-gradient(180deg, ${t.palette.background.default} 0%, ${t.palette.primary.main}08 55%, ${t.palette.secondary.main}10 100%)`,
        }}
      />

      {/* Primary watermark — anchored to bottom so it stays visible below content */}
      <Box
        aria-hidden
        sx={{
          position: 'absolute',
          left: '50%',
          bottom: { xs: -24, md: -8 },
          transform: 'translateX(-50%)',
          zIndex: 0,
          pointerEvents: 'none',
          display: 'flex',
        }}
      >
        <WarehouseWatermark opacity={isAuth ? 0.38 : 0.26} size={isAuth ? 560 : 480} />
      </Box>

      {/* Secondary accent — bottom-right */}
      <Box
        aria-hidden
        sx={{
          position: 'absolute',
          right: { xs: -48, md: -16 },
          bottom: { xs: -32, md: 0 },
          zIndex: 0,
          pointerEvents: 'none',
          display: { xs: 'none', sm: 'flex' },
        }}
      >
        <WarehouseWatermark opacity={isAuth ? 0.2 : 0.14} size={isAuth ? 320 : 280} />
      </Box>

      <Box sx={{ position: 'relative', zIndex: 1 }}>{children}</Box>
    </Box>
  );
}
