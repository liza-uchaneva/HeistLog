// frontend/src/services/api.ts

export interface UserDto {
  id: string
  displayName: string
  email: string
  linkedProviders: string[]
}

export interface GameDto {
  id: string
  name: string
  description: string | null
  createdAt: string
  role: string // "GM" | "Player"
}

export interface ParticipantDto {
  userId: string
  displayName: string
  role: string // "GM" | "Player"
}

export interface GameDetailDto {
  id: string
  name: string
  description: string | null
  createdAt: string
  myRole: string // "GM" | "Player"
  participants: ParticipantDto[]
}

export interface PlayerInviteDto {
  id: string
  gameId: string
  token: string
  createdAt: string
  expiresAt: string | null
  isUsed: boolean
}

export interface ObserverLinkDto {
  id: string
  gameId: string
  token: string
  createdAt: string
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
  // Auth
  me: () => fetchJson<UserDto>('/api/auth/me'),
  logout: () => fetchJson<void>('/api/auth/logout', { method: 'POST' }),

  // Games
  getGames: () => fetchJson<GameDto[]>('/api/games'),
  createGame: (name: string) =>
    fetchJson<GameDto>('/api/games', {
      method: 'POST',
      body: JSON.stringify({ name, description: null }),
    }),
  getGame: (id: string) => fetchJson<GameDetailDto>(`/api/games/${id}`),

  // GM tools
  generateInvite: (gameId: string) =>
    fetchJson<PlayerInviteDto>(`/api/games/${gameId}/invites`, { method: 'POST', body: '{}' }),
  generateObserverLink: (gameId: string) =>
    fetchJson<ObserverLinkDto>(`/api/games/${gameId}/observer-links`, { method: 'POST', body: '{}' }),
}
