// frontend/src/services/links.ts
// Links between people and factions (GM writes; everyone reads them through person/faction DTOs).
import { fetchJson } from './api'
import type { LinkColor } from '../components/links/linkColors'

// One link as seen from one end. direction is relative to that end: 'out' = this → other.
export interface EntityLinkDto {
  id: string
  otherId: string
  otherKind: 'person' | 'faction'
  otherName: string
  otherIsHidden: boolean
  direction: 'out' | 'in'
  label: string
  color: LinkColor
  isMutual: boolean
  isHiddenFromPlayers: boolean
}

export interface EntityLinkInput {
  fromId: string
  toId: string
  label: string
  color: LinkColor
  isMutual: boolean
  isHiddenFromPlayers: boolean
}

const base = (gameId: string) => `/api/games/${gameId}/links`
const json = (method: string, body?: unknown): RequestInit =>
  ({ method, body: body === undefined ? undefined : JSON.stringify(body) })

export const linksApi = {
  create: (gameId: string, body: EntityLinkInput) => fetchJson<{ id: string }>(base(gameId), json('POST', body)),
  update: (gameId: string, linkId: string, body: EntityLinkInput) =>
    fetchJson<void>(`${base(gameId)}/${linkId}`, json('PUT', body)),
  remove: (gameId: string, linkId: string) => fetchJson<void>(`${base(gameId)}/${linkId}`, json('DELETE')),
}
