// frontend/src/services/factions.ts
import { fetchJson } from './api'
import type { EntityNoteDto, LinkedClockDto } from './api'
import { prepareImageForUpload, uploadErrorMessage } from './imageUpload'
import type { LinkColor } from '../components/factions/linkColors'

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
  isHiddenFromPlayers: boolean // the person is hidden
  isMembershipHidden: boolean  // only this membership is hidden
}

// One link on a faction's page. direction is relative to that faction:
// 'out' = this → other, 'in' = other → this.
export interface FactionLinkDto {
  id: string
  otherFactionId: string
  otherName: string
  otherIsHidden: boolean
  direction: 'out' | 'in'
  label: string
  color: LinkColor
  isMutual: boolean
  isHiddenFromPlayers: boolean
}

export interface FactionLinkInput {
  fromFactionId: string
  toFactionId: string
  label: string
  color: LinkColor
  isMutual: boolean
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
  links: FactionLinkDto[]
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

// kind 'link': a faction→faction link (label/color set, value null; isHidden only ever true for the GM).
// kind 'crew': crew status, from 'crew' to a faction (value set, label/color null).
export interface FactionGraphEdgeDto {
  id: string
  kind: 'link' | 'crew'
  from: string
  to: string
  value: number | null
  label: string | null
  color: LinkColor | null
  isMutual: boolean
  isHidden: boolean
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

  createLink: (gameId: string, body: FactionLinkInput) =>
    fetchJson<{ id: string }>(`${base(gameId)}/links`, json('POST', body)),
  updateLink: (gameId: string, linkId: string, body: FactionLinkInput) =>
    fetchJson<void>(`${base(gameId)}/links/${linkId}`, json('PUT', body)),
  deleteLink: (gameId: string, linkId: string) =>
    fetchJson<void>(`${base(gameId)}/links/${linkId}`, json('DELETE')),

  addMember: (gameId: string, id: string, personId: string) =>
    fetchJson<FactionDto>(`${base(gameId)}/${id}/members/${personId}`, json('POST')),
  setMemberHidden: (gameId: string, id: string, personId: string, isHiddenFromPlayers: boolean) =>
    fetchJson<FactionDto>(`${base(gameId)}/${id}/members/${personId}/visibility`, json('PUT', { isHiddenFromPlayers })),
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
