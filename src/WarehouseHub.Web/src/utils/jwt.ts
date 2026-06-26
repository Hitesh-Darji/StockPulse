export function parseJwtPermissions(token: string): string[] {
  try {
    const payload = token.split('.')[1];
    const json = JSON.parse(atob(payload.replace(/-/g, '+').replace(/_/g, '/'))) as Record<string, unknown>;
    const perm = json.permission;
    if (Array.isArray(perm)) return perm.map(String);
    if (typeof perm === 'string') return [perm];
    return [];
  } catch {
    return [];
  }
}

export function parseJwtUserName(token: string): string {
  try {
    const payload = token.split('.')[1];
    const json = JSON.parse(atob(payload.replace(/-/g, '+').replace(/_/g, '/'))) as Record<string, string>;
    return json.unique_name ?? '';
  } catch {
    return '';
  }
}
