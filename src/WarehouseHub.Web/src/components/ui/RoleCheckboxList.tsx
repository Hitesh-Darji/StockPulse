import { Box, Checkbox, FormControlLabel, FormGroup, Typography } from '@mui/material';
import type { RoleItem } from '../../types/management';

type RoleCheckboxListProps = {
  roles: RoleItem[];
  selectedIds: string[];
  onChange: (ids: string[]) => void;
};

export function RoleCheckboxList({ roles, selectedIds, onChange }: RoleCheckboxListProps) {
  const toggle = (id: string) => {
    if (selectedIds.includes(id)) {
      onChange(selectedIds.filter((x) => x !== id));
    } else {
      onChange([...selectedIds, id]);
    }
  };

  return (
    <Box sx={{ border: 1, borderColor: 'divider', borderRadius: 2, p: 1.5, maxHeight: 200, overflow: 'auto' }}>
      <Typography variant="subtitle2" sx={{ mb: 1 }}>Assign Roles</Typography>
      <FormGroup>
        {roles.map((r) => (
          <FormControlLabel
            key={r.publicId}
            control={<Checkbox checked={selectedIds.includes(r.publicId)} onChange={() => toggle(r.publicId)} />}
            label={`${r.name}${r.description ? ` — ${r.description}` : ''}`}
          />
        ))}
      </FormGroup>
    </Box>
  );
}
