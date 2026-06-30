// frontend/src/services/sheets.ts
import { fetchJson } from './api'

// ---- schema types (mirror of the backend SchemaModels, camelCase JSON) ----

export interface SheetSchema {
  meta: SchemaMeta
  sections: SchemaSection[]
}
export interface SchemaMeta {
  game: string
  sheetType: string
  variant?: string
  version: string
}
export interface SchemaSection {
  id: string
  label?: string
  fields: SchemaField[]
}
export interface SchemaField {
  id: string
  label?: string
  type: string
  max?: number
  min?: number
  count?: number
  options?: string[]
  badges?: string[]
  addLabel?: string
  default?: unknown
  fields?: SchemaField[]          // section
  choices?: SchemaOption[]        // option-list
  left?: DualSide                 // dual-track
  right?: DualSide
  rows?: number                   // grid
  cols?: number
  cells?: GridCell[]
  connections?: number[][][]      // [[[r,c],[r,c]], ...]
  track?: { max: number }         // xp-section
  prompts?: XpPrompt[]
  itemFields?: SchemaField[]      // repeatable
  items?: Record<string, unknown>[]
}
export interface SchemaOption { id: string; label: string; description?: string; count?: number }
export interface DualSide { id: string; label: string; max?: number; color: string }
export interface GridCell { row: number; col: number; label?: string; description?: string; fixed?: boolean }
export interface XpPrompt { text: string; blankId?: string }

// ---- DTO types ----

export interface TemplateDto {
  id: string
  name: string
  game: string
  sheetType: string
  createdAt: string
  inUse: boolean
}
export interface SheetValueWire { fieldPath: string; value: unknown }
export interface SheetInstanceDto {
  id: string
  gameId: string
  templateId: string
  templateName: string
  ownerType: string
  ownerId: string | null
  playersCanEdit: boolean
  schemaJson: string
  values: SheetValueWire[]
}
export interface SheetInstanceSummaryDto {
  id: string
  templateName: string
  ownerType: string
  ownerId: string | null
  playersCanEdit: boolean
}

// ---- API ----

export const sheetsApi = {
  listTemplates: () => fetchJson<TemplateDto[]>('/api/templates'),

  uploadTemplate: (yaml: string) =>
    fetchJson<TemplateDto>('/api/templates', {
      method: 'POST',
      body: JSON.stringify({ yaml }),
    }),

  deleteTemplate: (id: string) =>
    fetchJson<void>(`/api/templates/${id}`, { method: 'DELETE' }),

  createSheet: (gameId: string, templateId: string, ownerType: 'crew' | 'character', ownerId?: string | null) =>
    fetchJson<SheetInstanceDto>(`/api/games/${gameId}/sheets`, {
      method: 'POST',
      body: JSON.stringify({ templateId, ownerType, ownerId: ownerId ?? null }),
    }),

  listSheets: (gameId: string) =>
    fetchJson<SheetInstanceSummaryDto[]>(`/api/games/${gameId}/sheets`),

  getSheet: (gameId: string, id: string) =>
    fetchJson<SheetInstanceDto>(`/api/games/${gameId}/sheets/${id}`),

  deleteSheet: (gameId: string, id: string) =>
    fetchJson<void>(`/api/games/${gameId}/sheets/${id}`, { method: 'DELETE' }),

  setSheetSettings: (gameId: string, id: string, playersCanEdit: boolean) =>
    fetchJson<{ playersCanEdit: boolean }>(`/api/games/${gameId}/sheets/${id}/settings`, {
      method: 'PATCH',
      body: JSON.stringify({ playersCanEdit }),
    }),

  patchField: (gameId: string, id: string, fieldPath: string, value: unknown | null) =>
    fetchJson<{ fieldPath: string; value: unknown }>(`/api/games/${gameId}/sheets/${id}/fields`, {
      method: 'PATCH',
      body: JSON.stringify({ fieldPath, value }),
    }),
}
