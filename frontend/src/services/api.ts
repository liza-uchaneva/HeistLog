export interface UserDto {
  id: string
  displayName: string
  email: string
  linkedProviders: string[]
}

async function fetchJson<T>(url: string, options?: RequestInit): Promise<T> {
  const res = await fetch(url, {
    credentials: 'include', // send session cookie on every request
    headers: { 'Content-Type': 'application/json' },
    ...options,
  })
  if (res.status === 401) throw new Error('Unauthorized')
  if (!res.ok) throw new Error(`${res.status} ${res.statusText}`)
  if (res.status === 204) return undefined as T
  return res.json()
}

export const api = {
  me: () => fetchJson<UserDto>('/api/auth/me'),
  logout: () => fetchJson<void>('/api/auth/logout', { method: 'POST' }),
}
