/** Accepts only in-app paths under /app; anything else falls back to /app. */
export function safeReturnUrl(value: string | null | undefined): string {
  if (!value || !value.startsWith('/app') || value.includes('//') || value.includes('\\')) {
    return '/app';
  }
  return value;
}
