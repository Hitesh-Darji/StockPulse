import { Alert } from '@mui/material';

type FormValidationAlertProps = {
  show: boolean;
  message?: string;
};

export function FormValidationAlert({ show, message = 'Please fix the highlighted fields before saving.' }: FormValidationAlertProps) {
  if (!show) return null;
  return <Alert severity="warning">{message}</Alert>;
}
