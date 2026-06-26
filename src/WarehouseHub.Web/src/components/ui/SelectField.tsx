import { MenuItem, TextField, type TextFieldProps } from '@mui/material';

type Option = { value: string; label: string };

type SelectFieldProps = Omit<TextFieldProps, 'select' | 'onChange' | 'value'> & {
  value: string;
  onChange: (value: string) => void;
  options: Option[];
  placeholder?: string;
};

export function SelectField({
  value,
  onChange,
  options,
  placeholder,
  label,
  error,
  helperText,
  required,
  ...rest
}: SelectFieldProps) {
  const hint = placeholder ?? (label ? `Select ${label}…` : 'Select…');

  return (
    <TextField
      {...rest}
      select
      required={required}
      label={label}
      value={value}
      onChange={(e) => onChange(e.target.value)}
      error={error}
      helperText={helperText}
      slotProps={{
        select: { displayEmpty: true },
        inputLabel: { shrink: true },
      }}
    >
      <MenuItem value="" disabled>
        <em>{hint}</em>
      </MenuItem>
      {options.map((o) => (
        <MenuItem key={o.value} value={o.value}>{o.label}</MenuItem>
      ))}
    </TextField>
  );
}
