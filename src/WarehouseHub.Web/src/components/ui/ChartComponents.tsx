import { Box, Typography } from '@mui/material';
import { messages } from '../../config/messages';

type ChartItem = { label: string; value: number; color?: string };

const DEFAULT_COLORS = ['#0d9488', '#0891b2', '#7c3aed', '#d97706', '#dc2626', '#059669', '#2563eb', '#b45309'];

function polarToCartesian(cx: number, cy: number, r: number, angleDeg: number) {
  const rad = ((angleDeg - 90) * Math.PI) / 180;
  return { x: cx + r * Math.cos(rad), y: cy + r * Math.sin(rad) };
}

function describeArc(cx: number, cy: number, r: number, startAngle: number, endAngle: number) {
  const start = polarToCartesian(cx, cy, r, endAngle);
  const end = polarToCartesian(cx, cy, r, startAngle);
  const largeArc = endAngle - startAngle <= 180 ? 0 : 1;
  return `M ${start.x} ${start.y} A ${r} ${r} 0 ${largeArc} 0 ${end.x} ${end.y} L ${cx} ${cy} Z`;
}

type PieChartProps = {
  title: string;
  items: ChartItem[];
  variant?: 'pie' | 'donut';
};

export function PieChart({ title, items, variant = 'pie' }: PieChartProps) {
  const total = items.reduce((sum, x) => sum + x.value, 0);
  const size = 200;
  const cx = size / 2;
  const cy = size / 2;
  const outerR = 90;
  const innerR = variant === 'donut' ? 52 : 0;
  let angle = 0;

  return (
    <Box>
      <Typography variant="h6" sx={{ mb: 2, fontWeight: 700 }}>{title}</Typography>
      {items.length === 0 || total === 0 ? (
        <Typography color="text.secondary">{messages.empty.chart}</Typography>
      ) : (
        <Box sx={{ display: 'flex', gap: 2, flexWrap: 'wrap', alignItems: 'center' }}>
          <svg width={size} height={size} viewBox={`0 0 ${size} ${size}`}>
            {items.map((item, i) => {
              const slice = (item.value / total) * 360;
              const start = angle;
              angle += slice;
              const color = item.color ?? DEFAULT_COLORS[i % DEFAULT_COLORS.length];
              if (variant === 'donut') {
                const path = describeArc(cx, cy, outerR, start, start + slice);
                const innerStart = polarToCartesian(cx, cy, innerR, start + slice);
                const innerEnd = polarToCartesian(cx, cy, innerR, start);
                const d = `${path} L ${innerEnd.x} ${innerEnd.y} A ${innerR} ${innerR} 0 ${slice > 180 ? 1 : 0} 1 ${innerStart.x} ${innerStart.y} Z`;
                return <path key={item.label} d={d} fill={color} opacity={0.92} />;
              }
              return (
                <path
                  key={item.label}
                  d={describeArc(cx, cy, outerR, start, start + slice)}
                  fill={color}
                  opacity={0.92}
                />
              );
            })}
            {variant === 'donut' && (
              <text x={cx} y={cy} textAnchor="middle" dominantBaseline="middle" fontSize="14" fontWeight="700" fill="currentColor">
                {total.toLocaleString()}
              </text>
            )}
          </svg>
          <Box sx={{ flex: 1, minWidth: 140 }}>
            {items.map((item, i) => (
              <Box key={item.label} sx={{ display: 'flex', alignItems: 'center', gap: 1, mb: 0.75 }}>
                <Box sx={{ width: 10, height: 10, borderRadius: '50%', bgcolor: item.color ?? DEFAULT_COLORS[i % DEFAULT_COLORS.length] }} />
                <Typography variant="body2" sx={{ flex: 1 }}>{item.label}</Typography>
                <Typography variant="body2" sx={{ fontWeight: 700 }}>{item.value.toLocaleString()}</Typography>
              </Box>
            ))}
          </Box>
        </Box>
      )}
    </Box>
  );
}

type LinePoint = { label: string; value: number };

type LineChartProps = {
  title: string;
  points: LinePoint[];
  color?: string;
};

export function LineChart({ title, points, color = '#0d9488' }: LineChartProps) {
  const width = 320;
  const height = 160;
  const pad = 24;
  const max = Math.max(...points.map((p) => p.value), 1);
  const step = points.length > 1 ? (width - pad * 2) / (points.length - 1) : 0;

  const coords = points.map((p, i) => ({
    x: pad + i * step,
    y: height - pad - ((p.value / max) * (height - pad * 2)),
    ...p,
  }));

  const linePath = coords.map((c, i) => `${i === 0 ? 'M' : 'L'} ${c.x} ${c.y}`).join(' ');
  const areaPath = coords.length > 0
    ? `${linePath} L ${coords[coords.length - 1].x} ${height - pad} L ${coords[0].x} ${height - pad} Z`
    : '';

  return (
    <Box>
      <Typography variant="h6" sx={{ mb: 2, fontWeight: 700 }}>{title}</Typography>
      {points.length === 0 ? (
        <Typography color="text.secondary">{messages.empty.chart}</Typography>
      ) : (
        <>
          <svg width="100%" height={height} viewBox={`0 0 ${width} ${height}`} preserveAspectRatio="none">
            <path d={areaPath} fill={color} opacity={0.12} />
            <path d={linePath} fill="none" stroke={color} strokeWidth={2.5} strokeLinejoin="round" />
            {coords.map((c) => (
              <circle key={c.label} cx={c.x} cy={c.y} r={4} fill={color} />
            ))}
          </svg>
          <Box sx={{ display: 'flex', justifyContent: 'space-between', mt: 1 }}>
            {points.map((p) => (
              <Typography key={p.label} variant="caption" color="text.secondary">{p.label}</Typography>
            ))}
          </Box>
        </>
      )}
    </Box>
  );
}
