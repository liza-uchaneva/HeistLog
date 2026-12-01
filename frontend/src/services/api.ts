// frontend/src/services/api.ts
import { prepareImageForUpload, uploadErrorMessage } from './imageUpload'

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
  isTemporary: boolean
  createdAt: string
}

export interface EntityNoteDto {
  id: string
  content: string
  visibility: 'Public' | 'Personal'
  authorId: string
  authorDisplayName: string
  createdAt: string
}

export interface LinkedClockDto {
  id: string
  name: string
  currentValue: number
  segmentCount: number
  isTemporary: boolean
}

export interface PersonDto {
  id: string
  name: string
  description: string | null
  imageUrl: string | null
  isHiddenFromPlayers: boolean
  notes: EntityNoteDto[]
  linkedClocks: LinkedClockDto[]
}

export interface PlaceDto {
  id: string
  name: string
  description: string | null
  imageUrl: string | null
  isHiddenFromPlayers: boolean
  notes: EntityNoteDto[]
  linkedClocks: LinkedClockDto[]
}

export type ConsumeResult =
  | { ok: true; game: GameDto }
  | { ok: false; code: 'invalid' | 'used_or_expired' | 'already_participant' | 'unknown' }

export async function fetchJson<T>(url: string, options?: RequestInit): Promise<T> {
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

  updateGame: (gameId: string, body: { name: string; description: string | null }) =>
    fetchJson<GameDetailDto>(`/api/games/${gameId}`, {
      method: 'PATCH',
      body: JSON.stringify(body),
    }),

  deleteGame: (gameId: string) =>
    fetchJson<void>(`/api/games/${gameId}`, { method: 'DELETE' }),

  removeParticipant: (gameId: string, userId: string) =>
    fetchJson<void>(`/api/games/${gameId}/participants/${userId}`, { method: 'DELETE' }),

  leaveGame: (gameId: string) =>
    fetchJson<void>(`/api/games/${gameId}/participants/me`, { method: 'DELETE' }),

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
    isTemporary: boolean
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
    isTemporary: boolean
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

  deleteTemporaryClocks: (gameId: string) =>
    fetchJson<void>(`/api/games/${gameId}/clocks/temporary`, { method: 'DELETE' }),

  // People
  getPeople: (gameId: string) =>
    fetchJson<PersonDto[]>(`/api/games/${gameId}/people`),

  createPerson: (gameId: string, body: { name: string; description: string | null }) =>
    fetchJson<PersonDto>(`/api/games/${gameId}/people`, {
      method: 'POST',
      body: JSON.stringify(body),
    }),

  updatePerson: (gameId: string, personId: string, body: { name: string; description: string | null }) =>
    fetchJson<PersonDto>(`/api/games/${gameId}/people/${personId}`, {
      method: 'PATCH',
      body: JSON.stringify(body),
    }),

  deletePerson: (gameId: string, personId: string) =>
    fetchJson<void>(`/api/games/${gameId}/people/${personId}`, { method: 'DELETE' }),

  togglePersonVisibility: (gameId: string, personId: string, isHiddenFromPlayers: boolean) =>
    fetchJson<PersonDto>(`/api/games/${gameId}/people/${personId}/visibility`, {
      method: 'PATCH',
      body: JSON.stringify({ isHiddenFromPlayers }),
    }),

  uploadPersonImage: async (gameId: string, personId: string, file: File): Promise<PersonDto> => {
    const form = new FormData()
    form.append('image', await prepareImageForUpload(file))
    const res = await fetch(`/api/games/${gameId}/people/${personId}/image`, {
      method: 'POST',
      credentials: 'include',
      body: form,
    })
    if (!res.ok) throw new Error(await uploadErrorMessage(res))
    return res.json()
  },

  deletePersonImage: (gameId: string, personId: string) =>
    fetchJson<PersonDto>(`/api/games/${gameId}/people/${personId}/image`, { method: 'DELETE' }),

  addPersonNote: (gameId: string, personId: string, body: { content: string; visibility: string }) =>
    fetchJson<EntityNoteDto>(`/api/games/${gameId}/people/${personId}/notes`, {
      method: 'POST',
      body: JSON.stringify(body),
    }),

  deletePersonNote: (gameId: string, personId: string, noteId: string) =>
    fetchJson<void>(`/api/games/${gameId}/people/${personId}/notes/${noteId}`, { method: 'DELETE' }),

  linkClockToPerson: (gameId: string, personId: string, clockId: string) =>
    fetchJson<PersonDto>(`/api/games/${gameId}/people/${personId}/clocks/${clockId}`, { method: 'POST' }),

  unlinkClockFromPerson: (gameId: string, personId: string, clockId: string) =>
    fetchJson<PersonDto>(`/api/games/${gameId}/people/${personId}/clocks/${clockId}`, { method: 'DELETE' }),

  // Places
  getPlaces: (gameId: string) =>
    fetchJson<PlaceDto[]>(`/api/games/${gameId}/places`),

  createPlace: (gameId: string, body: { name: string; description: string | null }) =>
    fetchJson<PlaceDto>(`/api/games/${gameId}/places`, {
      method: 'POST',
      body: JSON.stringify(body),
    }),

  updatePlace: (gameId: string, placeId: string, body: { name: string; description: string | null }) =>
    fetchJson<PlaceDto>(`/api/games/${gameId}/places/${placeId}`, {
      method: 'PATCH',
      body: JSON.stringify(body),
    }),

  deletePlace: (gameId: string, placeId: string) =>
    fetchJson<void>(`/api/games/${gameId}/places/${placeId}`, { method: 'DELETE' }),

  togglePlaceVisibility: (gameId: string, placeId: string, isHiddenFromPlayers: boolean) =>
    fetchJson<PlaceDto>(`/api/games/${gameId}/places/${placeId}/visibility`, {
      method: 'PATCH',
      body: JSON.stringify({ isHiddenFromPlayers }),
    }),

  uploadPlaceImage: async (gameId: string, placeId: string, file: File): Promise<PlaceDto> => {
    const form = new FormData()
    form.append('image', await prepareImageForUpload(file))
    const res = await fetch(`/api/games/${gameId}/places/${placeId}/image`, {
      method: 'POST',
      credentials: 'include',
      body: form,
    })
    if (!res.ok) throw new Error(await uploadErrorMessage(res))
    return res.json()
  },

  deletePlaceImage: (gameId: string, placeId: string) =>
    fetchJson<PlaceDto>(`/api/games/${gameId}/places/${placeId}/image`, { method: 'DELETE' }),

  addPlaceNote: (gameId: string, placeId: string, body: { content: string; visibility: string }) =>
    fetchJson<EntityNoteDto>(`/api/games/${gameId}/places/${placeId}/notes`, {
      method: 'POST',
      body: JSON.stringify(body),
    }),

  deletePlaceNote: (gameId: string, placeId: string, noteId: string) =>
    fetchJson<void>(`/api/games/${gameId}/places/${placeId}/notes/${noteId}`, { method: 'DELETE' }),

  linkClockToPlace: (gameId: string, placeId: string, clockId: string) =>
    fetchJson<PlaceDto>(`/api/games/${gameId}/places/${placeId}/clocks/${clockId}`, { method: 'POST' }),

  unlinkClockFromPlace: (gameId: string, placeId: string, clockId: string) =>
    fetchJson<PlaceDto>(`/api/games/${gameId}/places/${placeId}/clocks/${clockId}`, { method: 'DELETE' }),
}
