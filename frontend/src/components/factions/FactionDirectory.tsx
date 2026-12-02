// frontend/src/components/factions/FactionDirectory.tsx
// The Factions tab: a Directory | Map switch (Map comes later), the GM's template control and
// create form, and the list of factions. Clicking a faction opens its page.
import { useEffect, useRef, useState } from 'react'
import { useNavigate, useSearchParams } from 'react-router-dom'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import type { ClockDto } from '../../services/api'
import { factionKeys, factionsApi } from '../../services/factions'
import type { FactionDto } from '../../services/factions'
import { FactionMap } from './FactionMap'
import { FactionTemplateControl } from './FactionTemplateControl'
import { StatusBadge } from './StatusBadge'

interface FactionDirectoryProps {
  gameId: string
  isGm: boolean
  availableClocks: ClockDto[]
}

export function FactionDirectory({ gameId, isGm, availableClocks }: FactionDirectoryProps) {
  const navigate = useNavigate()
  const queryClient = useQueryClient()

  // Directory | Map lives in the URL (?view=map) next to ?tab=factions.
  const [searchParams, setSearchParams] = useSearchParams()
  const view = searchParams.get('view') === 'map' ? 'map' : 'directory'
  const setView = (next: 'directory' | 'map') =>
    setSearchParams(prev => {
      const p = new URLSearchParams(prev)
      if (next === 'map') p.set('view', 'map')
      else p.delete('view')
      return p
    }, { replace: true })

  const { data: factions = [], isLoading } = useQuery({
    queryKey: factionKeys.list(gameId),
    queryFn: () => factionsApi.list(gameId),
  })

  const [showCreate, setShowCreate] = useState(false)
  const [createName, setCreateName] = useState('')
  const [createDesc, setCreateDesc] = useState('')
  const [createImage, setCreateImage] = useState<File | null>(null)
  const [createClockIds, setCreateClockIds] = useState<string[]>([])
  const [creating, setCreating] = useState(false)
  const [createError, setCreateError] = useState<string | null>(null)
  const fileRef = useRef<HTMLInputElement>(null)

  const [previewUrl, setPreviewUrl] = useState<string | null>(null)
  useEffect(() => {
    if (!createImage) { setPreviewUrl(null); return }
    const url = URL.createObjectURL(createImage)
    setPreviewUrl(url)
    return () => URL.revokeObjectURL(url)
  }, [createImage])

  function resetCreate() {
    setCreateName('')
    setCreateDesc('')
    setCreateImage(null)
    setCreateClockIds([])
    setCreateError(null)
    setShowCreate(false)
  }

  function toggleCreateClock(clockId: string) {
    setCreateClockIds(ids => ids.includes(clockId) ? ids.filter(id => id !== clockId) : [...ids, clockId])
  }

  // Create first, then upload the picture and link clocks. If a follow-up step fails the
  // faction still exists, so the form says what to redo on its page.
  async function handleCreate(e: React.FormEvent) {
    e.preventDefault()
    if (!createName.trim() || creating) return
    setCreating(true)
    setCreateError(null)
    let faction: FactionDto | null = null
    const failed: string[] = []
    try {
      faction = await factionsApi.create(gameId, { name: createName.trim(), description: createDesc || null })
      if (createImage) {
        try {
          faction = await factionsApi.uploadImage(gameId, faction.id, createImage)
        } catch (err) {
          failed.push(`the picture (${err instanceof Error ? err.message : 'upload failed'})`)
        }
      }
      for (const clockId of createClockIds) {
        try {
          faction = await factionsApi.linkClock(gameId, faction.id, clockId)
        } catch {
          failed.push(`clock "${availableClocks.find(c => c.id === clockId)?.name ?? 'unknown'}"`)
        }
      }
    } catch {
      setCreateError("Couldn't create the faction.")
      return
    } finally {
      setCreating(false)
      if (faction) queryClient.invalidateQueries({ queryKey: factionKeys.list(gameId) })
    }

    if (failed.length > 0) {
      setCreateName('')
      setCreateDesc('')
      setCreateImage(null)
      setCreateClockIds([])
      setCreateError(`Faction added, but ${failed.join(' and ')} couldn't be attached. Add it on the faction's page.`)
      return
    }
    resetCreate()
  }

  const inputClass =
    'bg-hl-surface border border-hl-border rounded px-2 py-1 text-hl-text text-[11px] outline-none focus:border-hl-border-mid'
  const labelClass = 'text-hl-muted text-[9px] uppercase tracking-[1px]'

  return (
    <div className="bg-hl-surface border border-hl-border rounded px-3 py-2.5">
      {/* Directory | Map */}
      <div className="flex gap-1 text-[10px] mb-2">
        {(['directory', 'map'] as const).map(v => (
          <button
            key={v}
            type="button"
            onClick={() => setView(v)}
            className={`px-2 py-0.5 rounded cursor-pointer ${
              view === v ? 'bg-hl-gold-bg border border-hl-gold-border text-hl-gold' : 'text-hl-muted hover:text-hl-text-2'
            }`}
          >
            {v === 'directory' ? 'Directory' : 'Map'}
          </button>
        ))}
      </div>

      {view === 'map' && <FactionMap gameId={gameId} isGm={isGm} />}

      {view === 'directory' && <>
      {isGm && <FactionTemplateControl gameId={gameId} />}

      {isGm && !showCreate && (
        <div className="flex justify-end mb-1">
          <button
            onClick={() => setShowCreate(true)}
            className="text-hl-gold text-[10px] hover:underline cursor-pointer"
          >
            ⊕ Add faction
          </button>
        </div>
      )}

      {!isLoading && factions.length === 0 && !showCreate && (
        <div className="text-hl-border-mid text-[10px] text-center py-2">No factions yet.</div>
      )}

      {showCreate && (
        <form onSubmit={handleCreate} className="flex flex-col gap-2 bg-hl-inset border border-hl-border rounded px-3 py-2.5 mb-2">
          <div className="flex flex-col gap-0.5">
            <label className={labelClass}>Name</label>
            <input type="text" value={createName} onChange={e => setCreateName(e.target.value)} required autoFocus className={inputClass} />
          </div>
          <div className="flex flex-col gap-0.5">
            <label className={labelClass}>Description (optional)</label>
            <input type="text" value={createDesc} onChange={e => setCreateDesc(e.target.value)} className={inputClass} />
          </div>
          <div className="flex flex-col gap-0.5">
            <label className={labelClass}>Picture (optional)</label>
            <div className="flex items-center gap-2">
              {previewUrl && (
                <img src={previewUrl} alt="" className="w-10 h-10 object-cover object-top rounded border border-hl-border" />
              )}
              <button
                type="button"
                onClick={() => fileRef.current?.click()}
                className="bg-hl-surface border border-hl-border text-hl-text-2 text-[10px] px-2.5 py-1 rounded hover:border-hl-border-mid cursor-pointer"
              >
                {createImage ? 'Change picture' : 'Choose picture'}
              </button>
              {createImage && (
                <button
                  type="button"
                  onClick={() => setCreateImage(null)}
                  aria-label="Remove picture"
                  className="text-hl-muted text-[10px] hover:text-hl-red cursor-pointer"
                >
                  ✕
                </button>
              )}
              <input
                ref={fileRef}
                type="file"
                accept="image/*"
                className="hidden"
                onChange={e => {
                  setCreateImage(e.target.files?.[0] ?? null)
                  e.target.value = ''
                }}
              />
            </div>
          </div>
          {availableClocks.length > 0 && (
            <div className="flex flex-col gap-0.5">
              <label className={labelClass}>Link clocks (optional)</label>
              <div className="flex flex-wrap gap-1">
                {availableClocks.map(c => {
                  const selected = createClockIds.includes(c.id)
                  return (
                    <button
                      key={c.id}
                      type="button"
                      aria-pressed={selected}
                      onClick={() => toggleCreateClock(c.id)}
                      className={`border text-[10px] px-2 py-0.5 rounded cursor-pointer ${
                        selected
                          ? 'bg-hl-gold-bg border-hl-gold text-hl-gold'
                          : 'bg-hl-surface border-hl-border text-hl-text-2 hover:border-hl-gold hover:text-hl-gold'
                      }`}
                    >
                      {c.name}
                    </button>
                  )
                })}
              </div>
            </div>
          )}
          {createError && <div className="text-hl-red text-[10px]">{createError}</div>}
          <div className="flex gap-2">
            <button
              type="submit"
              disabled={creating}
              className="bg-hl-gold-bg border border-hl-gold-border text-hl-gold text-[10px] px-3 py-1 rounded hover:bg-hl-gold-border cursor-pointer disabled:opacity-50"
            >
              {creating ? 'Adding…' : 'Add faction'}
            </button>
            <button type="button" onClick={resetCreate} className="text-hl-muted text-[10px] hover:text-hl-text-2 cursor-pointer">
              Cancel
            </button>
          </div>
        </form>
      )}

      <div className="flex flex-col gap-1.5">
        {factions.map(f => (
          <button
            key={f.id}
            type="button"
            onClick={() => navigate(`/game/${gameId}/factions/${f.id}`)}
            className={`flex items-center gap-2.5 text-left bg-hl-inset rounded px-2.5 py-2 cursor-pointer hover:border-hl-border-mid ${
              f.isHiddenFromPlayers ? 'border border-dashed border-hl-entity-hidden opacity-70' : 'border border-hl-border'
            }`}
          >
            {f.imageUrl ? (
              <img src={f.imageUrl} alt="" className="w-8 h-8 object-cover object-top rounded border border-hl-border shrink-0" />
            ) : (
              <div className="w-8 h-8 rounded border border-hl-border bg-hl-surface text-hl-muted text-[12px] flex items-center justify-center shrink-0">
                {f.name.charAt(0).toUpperCase()}
              </div>
            )}
            <div className="flex-1 min-w-0">
              <div className="flex items-center gap-1.5 flex-wrap">
                <span className="text-hl-text text-[12px] truncate">{f.name}</span>
                <StatusBadge value={f.crewStatus} />
                {f.isHiddenFromPlayers && (
                  <span className="text-[9px] px-1 py-0.5 bg-hl-red-bg border border-hl-red-border text-hl-red rounded">hidden</span>
                )}
              </div>
              <div className="text-hl-muted text-[9px]">
                {f.memberCount === 0 ? 'No members' : f.memberCount === 1 ? '1 member' : `${f.memberCount} members`}
              </div>
            </div>
          </button>
        ))}
      </div>
      </>}
    </div>
  )
}
