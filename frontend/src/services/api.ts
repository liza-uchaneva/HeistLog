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
  clocks: ClockDto[]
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

export interface ClockDto {
  id: string
  gameId: string
  name: string
  segmentCount: number
  currentValue: number
  isVisibleToPlayers: boolean
  createdAt: string
}

export type ConsumeResult =
  | { ok: true; game: GameDto }
  | { ok: false; code: 'invalid' | 'used_or_expired' | 'already_participant' | 'unknown' }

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
  getGameAsObserver: (gameId: string, token: string) =>
    fetchJson<GameDetailDto>(`/api/games/${gameId}/observe?token=${encodeURIComponent(token)}`),

  // GM tools
  generateInvite: (gameId: string) =>
    fetchJson<PlayerInviteDto>(`/api/games/${gameId}/invites`, { method: 'POST', body: '{}' }),
  generateObserverLink: (gameId: string) =>
    fetchJson<ObserverLinkDto>(`/api/games/${gameId}/observer-links`, { method: 'POST', body: '{}' }),

  // Invites
  consumeInvite: async (token: string): Promise<ConsumeResult> => {
    const res = await fetch('/api/invites/consume', {
      method: 'POST',
      credentials: 'include',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ token }),
    })
    if (res.ok) {
      const game: GameDto = await res.json()
      return { ok: true, game }
    }
    let errorCode = 'unknown'
    try {
      const body = await res.json()
      errorCode = body?.error ?? 'unknown'
    } catch { /* ignore parse failure */ }
    if (res.status === 404) return { ok: false, code: 'invalid' }
    if (errorCode === 'invite_already_used' || errorCode === 'invite_expired')
      return { ok: false, code: 'used_or_expired' }
    if (errorCode === 'already_participant')
      return { ok: false, code: 'already_participant' }
    return { ok: false, code: 'unknown' }
  },

  // Clocks
  createClock: (gameId: string, body: {
    name: string
    segmentCount: number
    currentValue: number
    isVisibleToPlayers: boolean
  }) => fetchJson<ClockDto>(`/api/games/${gameId}/clocks`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body),
  }),

  updateClock: (gameId: string, clockId: string, body: {
    name: string
    segmentCount: number
    currentValue: number
    isVisibleToPlayers: boolean
  }) => fetchJson<ClockDto>(`/api/games/${gameId}/clocks/${clockId}`, {
    method: 'PATCH',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body),
  }),

  deleteClock: (gameId: string, clockId: string) =>
    fetchJson<void>(`/api/games/${gameId}/clocks/${clockId}`, { method: 'DELETE' }),

  incrementClock: (gameId: string, clockId: string) =>
    fetchJson<ClockDto>(`/api/games/${gameId}/clocks/${clockId}/increment`, { method: 'PATCH' }),

  decrementClock: (gameId: string, clockId: string) =>
    fetchJson<ClockDto>(`/api/games/${gameId}/clocks/${clockId}/decrement`, { method: 'PATCH' }),
}
