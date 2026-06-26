import { Alert } from '@mui/material';

type WorkflowBannerProps = {
  title: string;
  steps: string[];
};

export function WorkflowBanner({ title, steps }: WorkflowBannerProps) {
  return (
    <Alert severity="info" sx={{ mb: 2 }}>
      <strong>{title}</strong>
      <ol style={{ margin: '8px 0 0', paddingLeft: 20 }}>
        {steps.map((s) => <li key={s}>{s}</li>)}
      </ol>
    </Alert>
  );
}
