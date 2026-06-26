import { createTheme, type PaletteMode } from '@mui/material';

export function createAppTheme(mode: PaletteMode) {
  const isDark = mode === 'dark';

  return createTheme({
    palette: {
      mode,
      primary: { main: '#0d9488', light: '#2dd4bf', dark: '#0f766e', contrastText: '#ffffff' },
      secondary: { main: '#d97706', light: '#fbbf24', dark: '#b45309', contrastText: '#ffffff' },
      success: { main: '#059669' },
      warning: { main: '#d97706' },
      error: { main: '#dc2626' },
      info: { main: '#0891b2' },
      background: {
        default: isDark ? '#0c1222' : '#f4f7f6',
        paper: isDark ? '#151d2e' : '#ffffff',
      },
      text: {
        primary: isDark ? '#f1f5f9' : '#0f172a',
        secondary: isDark ? '#94a3b8' : '#64748b',
      },
      divider: isDark ? 'rgba(148,163,184,0.14)' : 'rgba(15,23,42,0.08)',
    },
    shape: { borderRadius: 14 },
    typography: {
      fontFamily: '"Inter", "Segoe UI", Roboto, Helvetica, Arial, sans-serif',
      h4: { fontWeight: 700, letterSpacing: '-0.02em' },
      h5: { fontWeight: 700, letterSpacing: '-0.01em' },
      h6: { fontWeight: 600 },
      button: { textTransform: 'none', fontWeight: 600 },
    },
    components: {
      MuiButton: {
        styleOverrides: {
          root: { borderRadius: 10, boxShadow: 'none', paddingInline: 18 },
          contained: {
            boxShadow: isDark ? '0 4px 14px rgba(13,148,136,0.35)' : '0 4px 14px rgba(13,148,136,0.22)',
          },
        },
      },
      MuiPaper: {
        styleOverrides: {
          root: {
            backgroundImage: 'none',
            backgroundColor: isDark ? 'rgba(21, 29, 46, 0.82)' : 'rgba(255, 255, 255, 0.82)',
            backdropFilter: 'blur(10px)',
            border: isDark ? '1px solid rgba(148,163,184,0.12)' : '1px solid rgba(15,23,42,0.06)',
          },
        },
      },
      MuiDialog: {
        styleOverrides: {
          paper: {
            borderRadius: 16,
          },
        },
      },
      MuiTextField: {
        defaultProps: {
          variant: 'outlined',
          slotProps: {
            inputLabel: { shrink: true },
          },
        },
      },
      MuiFormControl: {
        defaultProps: {
          variant: 'outlined',
        },
      },
      MuiInputLabel: {
        defaultProps: {
          shrink: true,
        },
      },
      MuiTableHead: {
        styleOverrides: {
          root: {
            '& .MuiTableCell-head': {
              fontWeight: 700,
              backgroundColor: isDark ? '#1e293b' : '#f0fdfa',
              color: isDark ? '#e2e8f0' : '#134e4a',
            },
          },
        },
      },
      MuiDrawer: {
        styleOverrides: {
          paper: {
            backgroundColor: isDark ? '#0f172a' : '#ffffff',
            borderRight: isDark ? '1px solid rgba(148,163,184,0.12)' : '1px solid rgba(15,23,42,0.06)',
          },
        },
      },
      MuiAppBar: {
        styleOverrides: {
          root: {
            backdropFilter: 'blur(12px)',
            backgroundColor: isDark ? 'rgba(15, 23, 42, 0.92)' : 'rgba(255, 255, 255, 0.92)',
          },
        },
      },
      MuiListItemButton: {
        styleOverrides: {
          root: {
            '&.Mui-selected': {
              background: isDark
                ? 'linear-gradient(90deg, rgba(13,148,136,0.35) 0%, rgba(13,148,136,0.15) 100%)'
                : 'linear-gradient(90deg, rgba(13,148,136,0.18) 0%, rgba(13,148,136,0.08) 100%)',
              color: isDark ? '#99f6e4' : '#0f766e',
              '& .MuiListItemIcon-root': { color: isDark ? '#5eead4' : '#0d9488' },
              '&:hover': {
                background: isDark
                  ? 'linear-gradient(90deg, rgba(13,148,136,0.45) 0%, rgba(13,148,136,0.2) 100%)'
                  : 'linear-gradient(90deg, rgba(13,148,136,0.24) 0%, rgba(13,148,136,0.12) 100%)',
              },
            },
          },
        },
      },
    },
  });
}
