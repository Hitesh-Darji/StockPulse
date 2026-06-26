import { Box } from '@mui/material';

type WarehouseWatermarkProps = {
  opacity?: number;
  size?: number;
};

/** Warehouse illustration watermark — inline SVG for reliable rendering. */
export function WarehouseWatermark({ opacity = 0.35, size = 420 }: WarehouseWatermarkProps) {
  return (
    <Box
      aria-hidden
      sx={{
        pointerEvents: 'none',
        width: size,
        height: size * 0.75,
        opacity,
        color: 'primary.main',
        flexShrink: 0,
      }}
    >
      <svg viewBox="0 0 800 600" width="100%" height="100%" fill="none" xmlns="http://www.w3.org/2000/svg">
        <path d="M120 420 L400 260 L680 420 L680 500 L120 500 Z" fill="currentColor" fillOpacity="0.2" stroke="currentColor" strokeWidth="3" />
        <path d="M200 420 L200 320 L320 250 L320 420" stroke="currentColor" strokeWidth="3" />
        <path d="M480 420 L480 250 L600 320 L600 420" stroke="currentColor" strokeWidth="3" />
        <rect x="350" y="360" width="100" height="140" fill="currentColor" fillOpacity="0.25" stroke="currentColor" strokeWidth="2" />
        <line x1="80" y1="500" x2="720" y2="500" stroke="currentColor" strokeWidth="3" />
        <rect x="140" y="180" width="520" height="40" rx="6" fill="currentColor" fillOpacity="0.15" stroke="currentColor" strokeWidth="2" />
        <rect x="160" y="120" width="80" height="60" rx="4" stroke="currentColor" strokeWidth="2" fill="currentColor" fillOpacity="0.12" />
        <rect x="280" y="100" width="80" height="80" rx="4" stroke="currentColor" strokeWidth="2" fill="currentColor" fillOpacity="0.12" />
        <rect x="400" y="110" width="80" height="70" rx="4" stroke="currentColor" strokeWidth="2" fill="currentColor" fillOpacity="0.12" />
        <rect x="520" y="130" width="80" height="50" rx="4" stroke="currentColor" strokeWidth="2" fill="currentColor" fillOpacity="0.12" />
        <path d="M100 200 L700 200" stroke="currentColor" strokeWidth="2" strokeDasharray="10 8" />
        <circle cx="650" cy="90" r="32" fill="currentColor" fillOpacity="0.15" stroke="currentColor" strokeWidth="2" />
        <path d="M628 90 L650 68 L672 90 L650 112 Z" fill="currentColor" fillOpacity="0.3" />
      </svg>
    </Box>
  );
}
