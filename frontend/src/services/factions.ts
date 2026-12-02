// frontend/src/services/factions.ts
import { fetchJson } from './api'
import type { EntityNoteDto, LinkedClockDto } from './api'
import { prepareImageForUpload, uploadErrorMessage } from './imageUpload'

export interface FactionSummaryDto {
  id: string
  name: string
  description: string | null
  imageUrl: string | null
  isHiddenFromPlayers: boolean
  crewStatus: number
  memberCount: number
}

export interface FactionMemberDto {
  personId: string
  name: string
  imageUrl: string | null
  isHiddenFromPlayers: boolean
}

// One row of "how they see others" / "how others see them". value 0 = Neutral.
export interface FactionRelationDto {
  factionId: string
  name: string
  imageUrl: string | null
  value: number
  isHiddenFromPlayers: boolean
}

export interface FactionDto {
  id: string
  name: string
  description: string | null
  imageUrl: string | null
  isHiddenFromPlayers: boolean
  crewStatus: number
  notes: EntityNoteDto[]
  linkedClocks: LinkedClockDto[]
  members: FactionMemberDto[]
  outgoing: FactionRelationDto[]
  incoming: FactionRelationDto[]
  sheetId: string | null
}

// A faction badge on a person's card.
export interface FactionBadge {
  id: string
  name: string
  imageUrl: string | null
}

export interface FactionTemplateDto {
  templateId: string
  name: string
}

export interface FactionGraphNodeDto {
  id: string // "crew" or a faction id
  name: string
  imageUrl: string | null
  isCrew: boolean
  isHidden: boolean
  x: number | null // GM-saved map position; null = not placed yet
  y: number | null
}

export interface FactionGraphEdgeDto {
  from: string
  to: string
  value: number
}

export interface FactionGraphDto {
  nodes: FactionGraphNodeDto[]
  edges: FactionGraphEdgeDto[]
}

export const factionKeys = {
  list: (gameId: string) => ['factions', gameId] as const,
  detailRoot: (gameId: string) => ['faction', gameId] as const,
  detail: (gameId: string, factionId: string) => ['faction', gameId, factionId] as const,
  template: (gameId: string) => ['factionTemplate', gameId] as const,
  graph: (gameId: string) => ['factionGraph', gameId] as const,
}

const base = (gameId: string) => `/api/games/${gameId}/factions`
const json = (method: string, body?: unknown): RequestInit =>
  ({ method, body: body === undefined ? undefined : JSON.stringify(body) })

export const factionsApi = {
  list: (gameId: string) => fetchJson<FactionSummaryDto[]>(base(gameId)),
  get: (gameId: string, id: string) => fetchJson<FactionDto>(`${base(gameId)}/${id}`),
  create: (gameId: string, body: { name: string; description: string | null }) =>
    fetchJson<FactionDto>(base(gameId), json('POST', body)),
  update: (gameId: string, id: string, body: { name: string; description: string | null }) =>
    fetchJson<FactionDto>(`${base(gameId)}/${id}`, json('PATCH', body)),
  setHidden: (gameId: string, id: string, isHiddenFromPlayers: boolean) =>
    fetchJson<FactionDto>(`${base(gameId)}/${id}/visibility`, json('PATCH', { isHiddenFromPlayers })),
  remove: (gameId: string, id: string) => fetchJson<void>(`${base(gameId)}/${id}`, json('DELETE')),

  uploadImage: async (gameId: string, id: string, file: File): Promise<FactionDto> => {
    const form = new FormData()
    form.append('image', await prepareImageForUpload(file))
    const res = await fetch(`${base(gameId)}/${id}/image`, { method: 'POST', credentials: 'include', body: form })
    if (!res.ok) throw new Error(await uploadErrorMessage(res))
    return res.json()
  },
  deleteImage: (gameId: string, id: string) => fetchJson<FactionDto>(`${base(gameId)}/${id}/image`, json('DELETE')),

  linkClock: (gameId: string, id: string, clockId: string) =>
    fetchJson<FactionDto>(`${base(gameId)}/${id}/clocks/${clockId}`, json('POST')),
  unlinkClock: (gameId: string, id: string, clockId: string) =>
    fetchJson<FactionDto>(`${base(gameId)}/${id}/clocks/${clockId}`, json('DELETE')),

  addNote: (gameId: string, id: string, body: { content: string; visibility: string }) =>
    fetchJson<EntityNoteDto>(`${base(gameId)}/${id}/notes`, json('POST', body)),
  deleteNote: (gameId: string, id: string, noteId: string) =>
    fetchJson<void>(`${base(gameId)}/${id}/notes/${noteId}`, json('DELETE')),

  setCrewStatus: (gameId: string, id: string, value: number) =>
    fetchJson<FactionDto>(`${base(gameId)}/${id}/crew-status`, json('PUT', { value })),
  setRelationship: (gameId: string, fromId: string, toId: string, value: number) =>
    fetchJson<void>(`${base(gameId)}/${fromId}/relationships/${toId}`, json('PUT', { value })),

  addMember: (gameId: string, id: string, personId: string) =>
    fetchJson<FactionDto>(`${base(gameId)}/${id}/members/${personId}`, json('POST')),
  removeMember: (gameId: string, id: string, personId: string) =>
    fetchJson<FactionDto>(`${base(gameId)}/${id}/members/${personId}`, json('DELETE')),

  // Resolves to null when the game has no faction template yet (204).
  getTemplate: async (gameId: string) =>
    (await fetchJson<FactionTemplateDto | undefined>(`${base(gameId)}/template`)) ?? null,
  setTemplate: (gameId: string, templateId: string) =>
    fetchJson<FactionTemplateDto>(`${base(gameId)}/template`, json('PUT', { templateId })),

  getGraph: (gameId: string) => fetchJson<FactionGraphDto>(`${base(gameId)}/graph`),
  // nodeId is "crew" or a faction id. GM only.
  setMapPosition: (gameId: string, nodeId: string, x: number, y: number) =>
    fetchJson<void>(`${base(gameId)}/map-position`, json('PUT', { nodeId, x, y })),
}
