import { useMemo, useState } from 'react'
import { useParams } from 'react-router-dom'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { useAuth } from '../hooks/useAuth'
import { useSignalR } from '../hooks/useSignalR'
import { api } from '../services/api'
import { sheetsApi, type SheetSchema, type SheetValueWire, type SheetInstanceDto } from '../services/sheets'
import { SheetProvider, useSheet } from '../context/SheetContext'
import { SheetRenderer } from '../components/sheets/SheetRenderer'
import { SheetNotes } from '../components/sheets/SheetNotes'
import { CrewSetupPanel } from '../components/sheets/CrewSetupPanel'
import { DraftSaveBar } from '../components/sheets/DraftSaveBar'

interface Draft {
  yaml: string
  schema: SheetSchema
}

// Rendered inside the draft SheetProvider so it can read the draft values on Save.
function DraftEditor({ draft, gameId, onSaved, onDiscard }: {
  draft: Draft
  gameId: string
  onSaved: () => void
  onDiscard: () => void
}) {
  const { values } = useSheet()
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState<string | null>(null)

  async function handleSave() {
    setSaving(true)
    setError(null)
    try {
      const template = await sheetsApi.uploadTemplate(draft.yaml)
      const initialValues: SheetValueWire[] = [...values.entries()].map(([fieldPath, value]) => ({ fieldPath, value }))
      await sheetsApi.createSheet(gameId, template.id, 'crew', null, initialValues, true)
      onSaved()
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Could not save the crew sheet.')
      setSaving(false)
    }
  }

  return (
    <>
      <SheetRenderer />
      {error && <div className="mt-2 text-[10px] text-hl-subtle">{error}</div>}
      <DraftSaveBar saving={saving} onSave={handleSave} onDiscard={onDiscard} />
    </>
  )
}

export function CrewPage() {
  const { id } = useParams<{ id: string }>()
  const { user } = useAuth()
  const queryClient = useQueryClient()
  const [draft, setDraft] = useState<Draft | null>(null)
  const [confirmingReplace, setConfirmingReplace] = useState(false)
  const [replacing, setReplacing] = useState(false)
  const [togglingEdit, setTogglingEdit] = useState(false)

  const { data: game } = useQuery({
    queryKey: ['game', id],
    queryFn: () => api.getGame(id!),
    enabled: !!id,
  })
  const isGm = game?.myRole === 'GM'

  const { data: sheets = [] } = useQuery({
    queryKey: ['sheets', id],
    queryFn: () => sheetsApi.listSheets(id!),
    enabled: !!id,
  })
  const crewSummary = sheets.find(s => s.ownerType === 'crew')

  const { data: crew } = useQuery({
    queryKey: ['sheet', id, crewSummary?.id],
    queryFn: () => sheetsApi.getSheet(id!, crewSummary!.id),
    enabled: !!id && !!crewSummary,
  })

  useSignalR(id!, {
    onSheetInstanceCreated: () => { queryClient.invalidateQueries({ queryKey: ['sheets', id] }) },
    onSheetInstanceDeleted: () => { queryClient.invalidateQueries({ queryKey: ['sheets', id] }) },
    onSheetSettingsUpdated: () => { queryClient.invalidateQueries({ queryKey: ['sheet', id, crewSummary?.id] }) },
    onSheetNoteAdded: (p) => {
      queryClient.setQueryData<SheetInstanceDto>(['sheet', id, crewSummary?.id], (old) =>
        old && old.id === p.instanceId
          ? { ...old, notes: old.notes.some(n => n.id === p.note.id) ? old.notes : [...old.notes, p.note] }
          : old
      )
    },
    onSheetNoteRemoved: (p) => {
      queryClient.setQueryData<SheetInstanceDto>(['sheet', id, crewSummary?.id], (old) =>
        old && old.id === p.instanceId
          ? { ...old, notes: old.notes.filter(n => n.id !== p.noteId) }
          : old
      )
    },
  })

  const liveSchema = useMemo<SheetSchema | null>(
    () => (crew ? (JSON.parse(crew.schemaJson) as SheetSchema) : null),
    [crew]
  )
  const canEditLive = crew ? (isGm || crew.playersCanEdit) : false

  // GM replaces the crew sheet: deletes the current instance (and all its data), then the
  // page falls back to the setup panel to upload a fresh one.
  async function handleReplace() {
    if (!crewSummary) return
    setReplacing(true)
    try {
      await sheetsApi.deleteSheet(id!, crewSummary.id)
      setConfirmingReplace(false)
      queryClient.invalidateQueries({ queryKey: ['sheets', id] })
    } finally {
      setReplacing(false)
    }
  }

  // GM grants or revokes player edit permission. The SignalR SheetSettingsUpdated event
  // (which the GM also receives) invalidates the sheet query, refetching the new flag.
  async function handleToggleEditing() {
    if (!crewSummary || !crew) return
    setTogglingEdit(true)
    try {
      await sheetsApi.setSheetSettings(id!, crewSummary.id, !crew.playersCanEdit)
    } finally {
      setTogglingEdit(false)
    }
  }

  // Notes are added/removed via the API; the SignalR handlers above update the cache
  // (the author always receives their own note event, so no manual cache write is needed here).
  async function handleAddNote(content: string, visibility: 'Public' | 'Personal') {
    if (crewSummary) await sheetsApi.addNote(id!, crewSummary.id, content, visibility)
  }
  async function handleDeleteNote(noteId: string) {
    if (crewSummary) await sheetsApi.deleteNote(id!, crewSummary.id, noteId)
  }

  // State 4: a live crew sheet exists.
  if (crewSummary) {
    if (!crew || !liveSchema) return <div className="p-4 text-xs text-hl-muted">Loading crew sheet…</div>
    return (
      <div className="flex flex-col gap-2">
        {isGm && (
          <div className="flex items-center justify-end gap-2 text-[10px]">
            {confirmingReplace ? (
              <>
                <span className="mr-auto text-hl-subtle">
                  This deletes the current crew sheet and all its data. This can&apos;t be undone.
                </span>
                <button
                  onClick={() => setConfirmingReplace(false)}
                  disabled={replacing}
                  className="rounded-full px-3 py-1 text-hl-muted hover:text-hl-text-2 transition-colors cursor-pointer disabled:opacity-50"
                >
                  Cancel
                </button>
                <button
                  onClick={handleReplace}
                  disabled={replacing}
                  className="rounded-full border border-hl-red-border bg-hl-red-bg px-3 py-1 text-hl-red transition-colors cursor-pointer disabled:opacity-50"
                >
                  {replacing ? 'Deleting…' : 'Delete & upload new'}
                </button>
              </>
            ) : (
              <>
                <span className="mr-auto text-hl-subtle">
                  {crew.playersCanEdit ? 'Players can edit this sheet.' : 'Players can only view this sheet.'}
                </span>
                <button
                  onClick={handleToggleEditing}
                  disabled={togglingEdit}
                  className="rounded-full border border-hl-border px-3 py-1 text-hl-muted hover:text-hl-text-2 transition-colors cursor-pointer disabled:opacity-50"
                >
                  {crew.playersCanEdit ? 'Disable player editing' : 'Enable player editing'}
                </button>
                <button
                  onClick={() => setConfirmingReplace(true)}
                  className="rounded-full px-3 py-1 text-hl-muted hover:text-hl-text-2 transition-colors cursor-pointer"
                >
                  Replace crew sheet
                </button>
              </>
            )}
          </div>
        )}
        <SheetProvider
          gameId={id!}
          instanceId={crew.id}
          schema={liveSchema}
          initialValues={crew.values}
          canEdit={canEditLive}
        >
          <SheetRenderer />
        </SheetProvider>
        <SheetNotes
          notes={crew.notes}
          currentUserId={user?.id ?? ''}
          isGm={isGm}
          onAddNote={handleAddNote}
          onDeleteNote={handleDeleteNote}
        />
      </div>
    )
  }

  // State 3: GM is editing an uploaded draft (nothing persisted yet).
  if (draft) {
    return (
      <SheetProvider gameId={id!} schema={draft.schema} initialValues={[]} canEdit>
        <DraftEditor
          draft={draft}
          gameId={id!}
          onSaved={() => {
            setDraft(null)
            queryClient.invalidateQueries({ queryKey: ['sheets', id] })
          }}
          onDiscard={() => setDraft(null)}
        />
      </SheetProvider>
    )
  }

  // State 1: no crew yet, GM → setup panel.
  if (isGm) {
    return <CrewSetupPanel onDraftReady={(yaml, schema) => setDraft({ yaml, schema })} />
  }

  // State 2: no crew yet, player.
  return <div className="p-4 text-xs text-hl-muted">The GM hasn&apos;t set up the crew sheet yet.</div>
}
