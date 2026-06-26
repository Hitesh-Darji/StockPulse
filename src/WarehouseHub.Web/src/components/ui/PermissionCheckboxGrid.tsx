import {
  Accordion,
  AccordionDetails,
  AccordionSummary,
  Box,
  Checkbox,
  FormControlLabel,
  FormGroup,
  Typography,
} from '@mui/material';
import ExpandMoreIcon from '@mui/icons-material/ExpandMore';
import type { PermissionItem } from '../../types/management';

type PermissionCheckboxGridProps = {
  permissions: PermissionItem[];
  selectedIds: string[];
  onChange: (ids: string[]) => void;
};

export function PermissionCheckboxGrid({ permissions, selectedIds, onChange }: PermissionCheckboxGridProps) {
  const modules = [...new Set(permissions.map((p) => p.module))].sort();

  const toggle = (id: string) => {
    if (selectedIds.includes(id)) {
      onChange(selectedIds.filter((x) => x !== id));
    } else {
      onChange([...selectedIds, id]);
    }
  };

  const toggleModule = (module: string, checked: boolean) => {
    const moduleIds = permissions.filter((p) => p.module === module).map((p) => p.publicId);
    if (checked) {
      onChange([...new Set([...selectedIds, ...moduleIds])]);
    } else {
      onChange(selectedIds.filter((id) => !moduleIds.includes(id)));
    }
  };

  return (
    <Box sx={{ maxHeight: 360, overflow: 'auto', border: 1, borderColor: 'divider', borderRadius: 2 }}>
      {modules.map((module) => {
        const modulePerms = permissions.filter((p) => p.module === module);
        const allSelected = modulePerms.every((p) => selectedIds.includes(p.publicId));
        const someSelected = modulePerms.some((p) => selectedIds.includes(p.publicId));
        return (
          <Accordion key={module} disableGutters elevation={0} sx={{ '&:before': { display: 'none' } }}>
            <AccordionSummary expandIcon={<ExpandMoreIcon />}>
              <FormControlLabel
                onClick={(e) => e.stopPropagation()}
                onFocus={(e) => e.stopPropagation()}
                control={
                  <Checkbox
                    checked={allSelected}
                    indeterminate={someSelected && !allSelected}
                    onChange={(e) => toggleModule(module, e.target.checked)}
                  />
                }
                label={<Typography sx={{ fontWeight: 600 }}>{module}</Typography>}
              />
            </AccordionSummary>
            <AccordionDetails>
              <FormGroup sx={{ pl: 2 }}>
                {modulePerms.map((p) => (
                  <FormControlLabel
                    key={p.publicId}
                    control={<Checkbox checked={selectedIds.includes(p.publicId)} onChange={() => toggle(p.publicId)} />}
                    label={p.code}
                  />
                ))}
              </FormGroup>
            </AccordionDetails>
          </Accordion>
        );
      })}
    </Box>
  );
}
