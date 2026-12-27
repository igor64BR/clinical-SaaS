/**
 * Accepts only same-app absolute paths as returnUrl, so a crafted link cannot send the user
 * to another site after login (open redirect). Anything else falls back.
 */
export function safeReturnUrl(raw: string | null | undefined, fallback = '/app'): string {
  if (!raw || !raw.startsWith('/')) return fallback;
  let decoded: string;
  try {
    decoded = decodeURIComponent(raw);
  } catch {
    return fallback;
  }
  if (
    /^\/[\\/]/.test(raw) ||
    /^\/[\\/]/.test(decoded) ||
    [...decoded].some((c) => c.charCodeAt(0) < 0x20)
  ) {
    return fallback;
  }
  return raw;
}
