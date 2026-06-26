/** Shared user-facing copy for empty states, errors, and hints */
export const messages = {
  loadFailed: {
    dashboard: 'We could not load dashboard metrics. Please refresh the page or try again in a moment.',
    list: 'We could not load this list. Check your connection and ensure the API is running.',
    profile: 'Your profile could not be loaded. Please sign in again or contact an administrator.',
    settings: 'Settings could not be loaded. Verify the API connection and try again.',
    reports: 'Reports could not be loaded. Ensure you have access and the API is available.',
    auditLogs: 'Audit logs could not be loaded. Check your permissions and API connection.',
    notifications: 'Notifications could not be loaded. Please try again shortly.',
  },
  empty: {
    list: 'No records match your search. Try different keywords or add a new entry.',
    chart: 'No data available yet. Activity will appear here once records are created.',
    movements: 'No stock movements recorded yet. Receipts, transfers, and adjustments will show here.',
    notifications: 'You are all caught up — no notifications to display.',
  },
  hints: {
    gridSelect: 'Select a row to edit, delete, or run actions.',
  },
} as const;
