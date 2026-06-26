const THEME_STORAGE_KEY = 'stockpulse-theme';

export type ThemeMode = 'light' | 'dark';

export function loadStoredTheme(): ThemeMode {
  const stored = localStorage.getItem(THEME_STORAGE_KEY);
  if (stored === 'light' || stored === 'dark') {
    return stored;
  }
  return 'light';
}

export function saveStoredTheme(mode: ThemeMode): void {
  localStorage.setItem(THEME_STORAGE_KEY, mode);
}
