import AddIcon from '@mui/icons-material/Add';
import DeleteOutlinedIcon from '@mui/icons-material/DeleteOutlined';
import EditOutlinedIcon from '@mui/icons-material/EditOutlined';
import FileDownloadOutlinedIcon from '@mui/icons-material/FileDownloadOutlined';
import SearchIcon from '@mui/icons-material/Search';
import { Box, Button, InputAdornment, Stack, TextField, Tooltip } from '@mui/material';
import type { ReactNode } from 'react';

type DataToolbarProps = {
  search: string;
  onSearchChange: (value: string) => void;
  onAdd?: () => void;
  onEdit?: () => void;
  onDelete?: () => void;
  onExport?: () => void;
  addLabel?: string;
  disableEdit?: boolean;
  disableDelete?: boolean;
  extraActions?: ReactNode;
};

export function DataToolbar({
  search,
  onSearchChange,
  onAdd,
  onEdit,
  onDelete,
  onExport,
  addLabel = 'Add New',
  disableEdit,
  disableDelete,
  extraActions,
}: DataToolbarProps) {
  return (
    <Stack direction={{ xs: 'column', md: 'row' }} spacing={2} sx={{ mb: 2, justifyContent: 'space-between' }}>
      <TextField
        size="small"
        placeholder="Search..."
        value={search}
        onChange={(e) => onSearchChange(e.target.value)}
        sx={{ minWidth: 280 }}
        slotProps={{
          input: {
            startAdornment: (
              <InputAdornment position="start">
                <SearchIcon fontSize="small" color="action" />
              </InputAdornment>
            ),
          },
        }}
      />
      <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap' }}>
        {onExport && (
          <Tooltip title="Export">
            <Button variant="outlined" startIcon={<FileDownloadOutlinedIcon />} onClick={onExport}>Export</Button>
          </Tooltip>
        )}
        {extraActions}
        {onEdit && (
          <Button variant="outlined" color="secondary" startIcon={<EditOutlinedIcon />} onClick={onEdit} disabled={disableEdit}>
            Edit
          </Button>
        )}
        {onDelete && (
          <Button variant="outlined" color="error" startIcon={<DeleteOutlinedIcon />} onClick={onDelete} disabled={disableDelete}>
            Delete
          </Button>
        )}
        {onAdd && (
          <Button variant="contained" startIcon={<AddIcon />} onClick={onAdd}>{addLabel}</Button>
        )}
      </Box>
    </Stack>
  );
}
