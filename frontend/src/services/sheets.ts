// frontend/src/services/sheets.ts
import { fetchJson, type EntityNoteDto } from './api'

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
  groups?: number[]               // checkbox-group: box-group sizes (sum to count); renders spaced chunks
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
  tableRows?: TableRow[]          // text-table
  segments?: number               // clock
  color?: string                  // clock, triangle-toggle (default gold)
}
export interface SchemaOption { id: string; label: string; description?: string; count?: number }
export interface DualSide { id: string; label: string; max?: number; color: string }
export interface GridCell { row: number; col: number; label?: string; description?: string; fixed?: boolean }
export interface XpPrompt { text: string; blankId?: string }
export interface TableRow { id: string; label?: string; note?: string; description?: string; cells: TableCell[] }
export interface TableCell { id: string; label?: string; placeholder?: string; width?: number; default?: unknown }

// ---- DTO types ----

export interface TemplateDto {
  id: string
  name: string
  game: string
  sheetType: string
  createdAt: string
  inUse: boolean
}
export interface BundledTemplateDto {
  name: string
  game: string
  sheetType: string
  fileName: string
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
  notes: EntityNoteDto[]
}
export interface SheetInstanceSummaryDto {
  id: string
  templateName: string
  ownerType: string
  ownerId: string | null
  playersCanEdit: boolean
}

export interface PlaybookDto {
  id: string
  templateId: string
  name: string
  sortOrder: number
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

  // Validate YAML and get the parsed schema without persisting. Throws Error(message) on 400.
  previewTemplate: async (yaml: string): Promise<SheetSchema> => {
    const res = await fetch('/api/templates/preview', {
      method: 'POST',
      credentials: 'include',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ yaml }),
    })
    if (!res.ok) {
      const message = await res.text().catch(() => '')
      throw new Error(message || `${res.status} ${res.statusText}`)
    }
    return res.json() as Promise<SheetSchema>
  },

  listBundled: () => fetchJson<BundledTemplateDto[]>('/api/templates/bundled'),

  downloadBundledText: async (fileName: string): Promise<string> => {
    const res = await fetch(`/api/templates/bundled/${encodeURIComponent(fileName)}`, {
      credentials: 'include',
    })
    if (!res.ok) throw new Error(`${res.status} ${res.statusText}`)
    return res.text()
  },

  createSheet: (
    gameId: string,
    templateId: string,
    ownerType: 'crew' | 'character',
    ownerId?: string | null,
    initialValues?: SheetValueWire[],
    playersCanEdit?: boolean,
  ) =>
    fetchJson<SheetInstanceDto>(`/api/games/${gameId}/sheets`, {
      method: 'POST',
      body: JSON.stringify({
        templateId,
        ownerType,
        ownerId: ownerId ?? null,
        initialValues: initialValues ?? null,
        playersCanEdit: playersCanEdit ?? null,
      }),
    }),

  listSheets: (gameId: string) =>
    fetchJson<SheetInstanceSummaryDto[]>(`/api/games/${gameId}/sheets`),

  getSheet: (gameId: string, id: string) =>
    fetchJson<SheetInstanceDto>(`/api/games/${gameId}/sheets/${id}`),

  deleteSheet: (gameId: string, id: string) =>
    fetchJson<void>(`/api/games/${gameId}/sheets/${id}`, { method: 'DELETE' }),

  addNote: (gameId: string, instanceId: string, content: string, visibility: 'Public' | 'Personal') =>
    fetchJson<EntityNoteDto>(`/api/games/${gameId}/sheets/${instanceId}/notes`, {
      method: 'POST',
      body: JSON.stringify({ content, visibility }),
    }),

  deleteNote: (gameId: string, instanceId: string, noteId: string) =>
    fetchJson<void>(`/api/games/${gameId}/sheets/${instanceId}/notes/${noteId}`, { method: 'DELETE' }),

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

  listPlaybooks: (gameId: string) =>
    fetchJson<PlaybookDto[]>(`/api/games/${gameId}/playbooks`),

  addPlaybook: (gameId: string, templateId: string) =>
    fetchJson<PlaybookDto>(`/api/games/${gameId}/playbooks`, {
      method: 'POST',
      body: JSON.stringify({ templateId }),
    }),

  removePlaybook: (gameId: string, playbookId: string) =>
    fetchJson<void>(`/api/games/${gameId}/playbooks/${playbookId}`, { method: 'DELETE' }),

  createCharacter: (gameId: string, templateId: string) =>
    fetchJson<SheetInstanceDto>(`/api/games/${gameId}/characters`, {
      method: 'POST',
      body: JSON.stringify({ templateId }),
    }),
}
