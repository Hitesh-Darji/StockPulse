import { Box, Typography } from '@mui/material';
import { messages } from '../../config/messages';

type SimpleBarChartProps = {
  title: string;
  items: { label: string; value: number; color?: string }[];
  color?: string;
};

export function SimpleBarChart({ title, items, color = '#0d9488' }: SimpleBarChartProps) {
  const max = Math.max(...items.map((x) => x.value), 1);

  return (
    <Box>
      <Typography variant="h6" sx={{ mb: 2, fontWeight: 700 }}>{title}</Typography>
      {items.length === 0 ? (
        <Typography color="text.secondary">{messages.empty.chart}</Typography>
      ) : items.map((item) => (
        <Box key={item.label} sx={{ mb: 1.5 }}>
          <Box sx={{ display: 'flex', justifyContent: 'space-between', mb: 0.5 }}>
            <Typography variant="body2">{item.label}</Typography>
            <Typography variant="body2" sx={{ fontWeight: 700 }}>{item.value.toLocaleString()}</Typography>
          </Box>
          <Box sx={{ height: 10, bgcolor: 'action.hover', borderRadius: 1.5, overflow: 'hidden' }}>
            <Box sx={{ width: `${(item.value / max) * 100}%`, height: '100%', bgcolor: item.color ?? color, borderRadius: 1.5, transition: 'width 0.4s ease' }} />
          </Box>
        </Box>
      ))}
    </Box>
  );
}

type GroupedBarProps = {
  title: string;
  groups: { label: string; pending: number; approved: number; completed: number }[];
};

export function GroupedStatusChart({ title, groups }: GroupedBarProps) {
  const max = Math.max(...groups.flatMap((g) => [g.pending, g.approved, g.completed]), 1);

  return (
    <Box>
      <Typography variant="h6" sx={{ mb: 2, fontWeight: 700 }}>{title}</Typography>
      {groups.map((g) => (
        <Box key={g.label} sx={{ mb: 2 }}>
          <Typography variant="body2" sx={{ fontWeight: 600, mb: 0.75 }}>{g.label}</Typography>
          {[
            { key: 'Pending', val: g.pending, color: '#f59e0b' },
            { key: 'Approved', val: g.approved, color: '#0891b2' },
            { key: 'Completed', val: g.completed, color: '#059669' },
          ].map((bar) => (
            <Box key={bar.key} sx={{ display: 'flex', alignItems: 'center', gap: 1, mb: 0.5 }}>
              <Typography variant="caption" sx={{ width: 72, color: 'text.secondary' }}>{bar.key}</Typography>
              <Box sx={{ flex: 1, height: 8, bgcolor: 'action.hover', borderRadius: 1, overflow: 'hidden' }}>
                <Box sx={{ width: `${(bar.val / max) * 100}%`, height: '100%', bgcolor: bar.color, borderRadius: 1 }} />
              </Box>
              <Typography variant="caption" sx={{ width: 24, textAlign: 'right' }}>{bar.val}</Typography>
            </Box>
          ))}
        </Box>
      ))}
    </Box>
  );
}
