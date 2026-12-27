const configured = import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:8000'

function baseUrl(value: string): string {
  if (value === '/') return ''
  const url = new URL(value)
  if (!['https:', 'http:'].includes(url.protocol) || url.username || url.password ||
      url.search || url.hash || url.pathname !== '/') {
    throw new Error('VITE_API_BASE_URL must be an HTTP(S) origin or /')
  }
  return url.origin
}

export const apiBaseUrl = baseUrl(configured)
