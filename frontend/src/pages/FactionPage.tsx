// frontend/src/pages/FactionPage.tsx
// Rendered inside GamePage (section="faction"): one faction's page, with a back arrow to the
// Factions tab. Everything here refetches when a FactionsChanged event arrives.
import { useMemo, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { useAuth } from '../hooks/useAuth'
import { api } from '../services/api'
import { factionKeys, factionsApi } from '../services/factions'
import { sheetsApi, type SheetSchema } from '../services/sheets'
import { SheetProvider } from '../context/SheetContext'
import { SheetRenderer } from '../components/sheets/SheetRenderer'
import { EntityImageModal } from '../components/EntityImageModal'
import { useConfirm } from '../hooks/useConfirm'
import { EntityNotes } from '../components/EntityNotes'
import { LinkedClocksPanel } from '../components/LinkedClocksPanel'
import { StatusBadge } from '../components/factions/StatusBadge'
import { StatusPicker } from '../components/factions/StatusPicker'
import { FactionMembers } from '../components/factions/FactionMembers'
import { EntityLinks, type LinkTargets } from '../components/links/EntityLinks'
import { linksApi } from '../services/links'

export function FactionPage() {
  const { id, factionId } = useParams<{ id: string; factionId: string }>()
  const gameId = id!
  const { user } = useAuth()
  const navigate = useNavigate()
  const queryClient = useQueryClient()

  const { data: game } = useQuery({ queryKey: ['game', gameId], queryFn: () => api.getGame(gameId) })
  const isGm = game?.myRole === 'GM'
  const gmUserId = game?.participants.find(p => p.role === 'GM')?.userId ?? ''

  const { data: faction, isLoading, isError } = useQuery({
    queryKey: factionKeys.detail(gameId, factionId!),
    queryFn: () => factionsApi.get(gameId, factionId!),
    enabled: !!factionId,
    retry: false,
  })

  const { data: people = [] } = useQuery({
    queryKey: ['people', gameId],
    queryFn: () => api.getPeople(gameId),
    enabled: isGm,
  })

  const { data: allFactions = [] } = useQuery({
    queryKey: factionKeys.list(gameId),
    queryFn: () => factionsApi.list(gameId),
    enabled: isGm,
  })
  const linkTargets = useMemo<LinkTargets>(() => ({
    factions: allFactions.filter(o => o.id !== factionId).map(o => ({ id: o.id, name: o.name })),
    people: people.map(p => ({ id: p.id, name: p.name })),
  }), [allFactions, people, factionId])

  const { data: sheet } = useQuery({
    queryKey: ['sheet', gameId, faction?.sheetId],
    queryFn: () => sheetsApi.getSheet(gameId, faction!.sheetId!),
    enabled: !!faction?.sheetId,
  })
  const schema = useMemo<SheetSchema | null>(
    () => (sheet ? (JSON.parse(sheet.schemaJson) as SheetSchema) : null),
    [sheet]
  )

  const [editing, setEditing] = useState(false)
  const [editName, setEditName] = useState('')
  const [editDesc, setEditDesc] = useState('')
  const [showImage, setShowImage] = useState(false)
  const { confirm, confirmDialog } = useConfirm()

  // Refresh this page and the directory right away (other clients hear FactionsChanged).
  function refresh() {
    queryClient.invalidateQueries({ queryKey: factionKeys.detailRoot(gameId) })
    queryClient.invalidateQueries({ queryKey: factionKeys.list(gameId) })
    queryClient.invalidateQueries({ queryKey: ['people', gameId] })
    queryClient.invalidateQueries({ queryKey: factionKeys.graph(gameId) })
  }
  async function act(fn: () => Promise<unknown>) {
    await fn()
    refresh()
  }

  const backTo = `/game/${gameId}?tab=factions`
  const back = (
    <Link
      to={backTo}
      title="Back to factions"
      aria-label="Back to factions"
      className="text-[18px] leading-none text-hl-icon hover:text-hl-text-2 transition-colors cursor-pointer"
    >
      ←
    </Link>
  )

  if (isLoading) {
    return <div className="rounded border border-hl-border bg-hl-surface p-4 text-hl-muted text-xs">Loading…</div>
  }
  if (isError || !faction) {
    return (
      <div className="flex flex-col gap-3 rounded border border-hl-border bg-hl-surface p-4">
        {back}
        <div className="text-hl-muted text-xs">This faction doesn't exist or isn't visible to you.</div>
      </div>
    )
  }

  const f = faction
  const canOpenImage = !!f.imageUrl || isGm

  return (
    <div className="flex flex-col gap-4 rounded border border-hl-border bg-hl-surface p-4">
      {/* Header */}
      <div className="flex items-start gap-3">
        {back}
        <div
          className={`w-[52px] h-[52px] rounded shrink-0 overflow-hidden ${canOpenImage ? 'cursor-pointer' : ''}`}
          onClick={() => canOpenImage && setShowImage(true)}
        >
          {f.imageUrl ? (
            <img src={f.imageUrl} alt={f.name} className="w-full h-full object-cover object-top rounded" />
          ) : isGm ? (
            <div className="w-full h-full border border-dashed border-hl-border-mid rounded flex items-center justify-center text-hl-border-mid text-lg hover:border-hl-gold hover:text-hl-gold">
              +
            </div>
          ) : (
            <div className="w-full h-full bg-hl-inset rounded flex items-center justify-center text-hl-muted text-[14px]">
              {f.name.charAt(0).toUpperCase()}
            </div>
          )}
        </div>
        <div className="flex-1 min-w-0 flex flex-col gap-1">
          <div className="flex items-center gap-2 flex-wrap">
            <span className="text-hl-text text-[14px] font-semibold">{f.name}</span>
            <StatusBadge value={f.crewStatus} />
            {f.isHiddenFromPlayers && (
              <span className="text-[9px] px-1 py-0.5 bg-hl-red-bg border border-hl-red-border text-hl-red rounded">hidden</span>
            )}
          </div>
          {isGm && (
            <div className="flex items-center gap-2">
              <span className="text-hl-muted text-[9px] uppercase tracking-[1px]">Crew status</span>
              <StatusPicker value={f.crewStatus} onChange={v => act(() => factionsApi.setCrewStatus(gameId, f.id, v))} />
            </div>
          )}
          {isGm && !editing && (
            <div className="flex gap-2 text-[10px]">
              <button
                onClick={() => { setEditName(f.name); setEditDesc(f.description ?? ''); setEditing(true) }}
                className="text-hl-text-2 hover:text-hl-text cursor-pointer"
              >
                Edit
              </button>
              <button
                onClick={() => act(() => factionsApi.setHidden(gameId, f.id, !f.isHiddenFromPlayers))}
                className="text-hl-text-2 hover:text-hl-text cursor-pointer"
              >
                {f.isHiddenFromPlayers ? 'Show' : 'Hide'}
              </button>
              <button
                onClick={async () => {
                  if (!(await confirm({ title: `Delete ${f.name}?`, message: "Its sheet, notes, members list and relationships will be deleted. This can't be undone." }))) return
                  await factionsApi.remove(gameId, f.id)
                  queryClient.invalidateQueries({ queryKey: factionKeys.list(gameId) })
                  navigate(backTo)
                }}
                className="text-hl-text-2 hover:text-red-400 cursor-pointer"
              >
                Delete
              </button>
            </div>
          )}
        </div>
      </div>

      {/* Edit form / description */}
      {editing ? (
        <form
          onSubmit={async e => {
            e.preventDefault()
            if (!editName.trim()) return
            await act(() => factionsApi.update(gameId, f.id, { name: editName.trim(), description: editDesc || null }))
            setEditing(false)
          }}
          className="flex flex-col gap-2 bg-hl-inset border border-hl-border rounded px-3 py-2.5"
        >
          <input
            type="text"
            value={editName}
            onChange={e => setEditName(e.target.value)}
            required
            aria-label="Name"
            className="bg-hl-surface border border-hl-border rounded px-2 py-1 text-hl-text text-[11px] outline-none focus:border-hl-border-mid"
          />
          <textarea
            value={editDesc}
            onChange={e => setEditDesc(e.target.value)}
            rows={3}
            aria-label="Description"
            placeholder="Description"
            className="bg-hl-surface border border-hl-border rounded px-2 py-1 text-hl-text text-[11px] outline-none focus:border-hl-border-mid resize-none"
          />
          <div className="flex gap-2">
            <button type="submit" className="bg-hl-gold-bg border border-hl-gold-border text-hl-gold text-[10px] px-3 py-1 rounded hover:bg-hl-gold-border cursor-pointer">
              Save
            </button>
            <button type="button" onClick={() => setEditing(false)} className="text-hl-muted text-[10px] hover:text-hl-text-2 cursor-pointer">
              Cancel
            </button>
          </div>
        </form>
      ) : (
        f.description && <div className="text-hl-text-2 text-[11px] leading-relaxed whitespace-pre-line">{f.description}</div>
      )}

      <LinkedClocksPanel
        linked={f.linkedClocks}
        available={game?.clocks ?? []}
        isGm={isGm}
        onLink={clockId => act(() => factionsApi.linkClock(gameId, f.id, clockId))}
        onUnlink={clockId => act(() => factionsApi.unlinkClock(gameId, f.id, clockId))}
      />

      {sheet && schema && (
        <SheetProvider
          key={sheet.schemaJson}
          gameId={gameId}
          instanceId={sheet.id}
          schema={schema}
          initialValues={sheet.values}
          canEdit={isGm}
        >
          <SheetRenderer />
        </SheetProvider>
      )}

      <FactionMembers
        gameId={gameId}
        members={f.members}
        people={people}
        isGm={isGm}
        onAdd={personId => act(() => factionsApi.addMember(gameId, f.id, personId))}
        onRemove={personId => act(() => factionsApi.removeMember(gameId, f.id, personId))}
        onToggleHidden={(personId, hidden) => act(() => factionsApi.setMemberHidden(gameId, f.id, personId, hidden))}
      />

      <EntityLinks
        gameId={gameId}
        selfId={f.id}
        links={f.links}
        targets={linkTargets}
        isGm={isGm}
        onCreate={body => act(() => linksApi.create(gameId, body))}
        onUpdate={(linkId, body) => act(() => linksApi.update(gameId, linkId, body))}
        onDelete={linkId => act(() => linksApi.remove(gameId, linkId))}
      />

      <EntityNotes
        notes={f.notes}
        currentUserId={user?.id ?? ''}
        gmUserId={gmUserId}
        isGm={isGm}
        onAdd={(content, visibility) => act(() => factionsApi.addNote(gameId, f.id, { content, visibility }))}
        onDelete={noteId => act(() => factionsApi.deleteNote(gameId, f.id, noteId))}
      />

      {showImage && (
        <EntityImageModal
          imageUrl={f.imageUrl}
          entityName={f.name}
          isGm={isGm}
          onUpload={file => act(() => factionsApi.uploadImage(gameId, f.id, file))}
          onRemove={() => act(() => factionsApi.deleteImage(gameId, f.id))}
          onClose={() => setShowImage(false)}
        />
      )}
      {confirmDialog}
    </div>
  )
}
