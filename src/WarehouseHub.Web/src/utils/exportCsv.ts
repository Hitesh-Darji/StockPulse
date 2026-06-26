import type { GridColumn } from '../components/ui/DataGridPanel';

function formatBooleanForExport(id: string, value: boolean): string {
  switch (id) {
    case 'isActive':
      return value ? 'Active' : 'Inactive';
    case 'isEnabled':
      return value ? 'Active' : 'Disabled';
    case 'isLocked':
      return value ? 'Yes' : 'No';
    case 'isLowStock':
      return value ? 'Low Stock' : 'OK';
    default:
      return value ? 'Yes' : 'No';
  }
}

function isDateField(id: string): boolean {
  return /date|at|when/i.test(id);
}

function formatDateValue(raw: unknown): string | null {
  if (raw === null || raw === undefined) return null;
  const d = raw instanceof Date ? raw : new Date(String(raw));
  if (Number.isNaN(d.getTime())) return null;
  const iso = typeof raw === 'string' ? raw : d.toISOString();
  return iso.includes('T') ? d.toLocaleString() : d.toLocaleDateString();
}

function formatTransactionType(value: string): string {
  return value.replace(/([A-Z])/g, ' $1').trim();
}

function serializeExportValue<T>(row: T, column: GridColumn<T>): string {
  if (column.exportValue) {
    const v = column.exportValue(row);
    return v === null || v === undefined ? '' : String(v);
  }

  const record = row as Record<string, unknown>;
  const raw = record[column.id];

  if (raw === null || raw === undefined) return '';

  if (typeof raw === 'boolean') {
    return formatBooleanForExport(column.id, raw);
  }

  if (Array.isArray(raw)) {
    return raw.length ? raw.map(String).join(', ') : '—';
  }

  if (isDateField(column.id)) {
    const formatted = formatDateValue(raw);
    if (formatted) return formatted;
  }

  if (column.id === 'transactionType' && typeof raw === 'string') {
    return formatTransactionType(raw);
  }

  if (column.id === 'quantityChange' && typeof raw === 'number') {
    return raw >= 0 ? `+${raw}` : String(raw);
  }

  if (typeof raw === 'number' && /amount|price|value|total/i.test(column.id)) {
    return raw.toLocaleString();
  }

  return String(raw);
}

function csvEscape(value: string): string {
  return `"${value.replace(/"/g, '""')}"`;
}

export function exportToCsv<T extends { publicId: string }>(
  filename: string,
  columns: GridColumn<T>[],
  rows: T[],
): void {
  const headers = columns.map((c) => csvEscape(c.label));
  const lines = rows.map((row) =>
    columns.map((c) => csvEscape(serializeExportValue(row, c))).join(','),
  );

  const csv = [headers.join(','), ...lines].join('\n');
  const blob = new Blob([csv], { type: 'text/csv;charset=utf-8;' });
  const url = URL.createObjectURL(blob);
  const link = document.createElement('a');
  link.href = url;
  link.download = `${filename}.csv`;
  link.click();
  URL.revokeObjectURL(url);
}
