// frontend/src/components/EntityList.tsx
import { useEffect, useMemo, useRef, useState } from 'react'
import { useLocation, useSearchParams } from 'react-router-dom'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '../services/api'
import type { PersonDto, PlaceDto, ClockDto, EntityNoteDto } from '../services/api'
import { factionKeys, factionsApi } from '../services/factions'
import { linksApi } from '../services/links'
import { EntityCard } from './EntityCard'
import { EntityLinks } from './links/EntityLinks'

type EntityDto = PersonDto | PlaceDto
type EntityType = 'person' | 'place'

interface EntityListProps {
  gameId: string
  entityType: EntityType
  entities: EntityDto[]
  isGm: boolean
  currentUserId: string
  gmUserId: string
  availableClocks: ClockDto[]
  onEntitiesChanged: (updated: EntityDto[]) => void
}

function upsert(list: EntityDto[], updated: EntityDto): EntityDto[] {
  const idx = list.findIndex(e => e.id === updated.id)
  return idx >= 0
    ? list.map((e, i) => (i === idx ? updated : e))
    : [...list, updated]
}

function updateNote(
  list: EntityDto[], entityId: string,
  fn: (notes: EntityNoteDto[]) => EntityNoteDto[]
): EntityDto[] {
  return list.map(e =>
    e.id === entityId ? { ...e, notes: fn(e.notes) } : e
  )
}

export function EntityList({
  gameId, entityType, entities, isGm, currentUserId, gmUserId, availableClocks, onEntitiesChanged,
}: EntityListProps) {
  const [showCreate, setShowCreate] = useState(false)
  const [createName, setCreateName] = useState('')
  const [createDesc, setCreateDesc] = useState('')
  const [createImage, setCreateImage] = useState<File | null>(null)
  const [createClockIds, setCreateClockIds] = useState<string[]>([])
  const [creating, setCreating] = useState(false)
  const [createError, setCreateError] = useState<string | null>(null)
  const fileRef = useRef<HTMLInputElement>(null)

  // Thumbnail for the chosen picture; revoked when it changes or the form closes.
  const [previewUrl, setPreviewUrl] = useState<string | null>(null)
  useEffect(() => {
    if (!createImage) { setPreviewUrl(null); return }
    const url = URL.createObjectURL(createImage)
    setPreviewUrl(url)
    return () => URL.revokeObjectURL(url)
  }, [createImage])

  // People: ?person=<id> (from a link or the map) opens that card expanded and scrolls to it.
  const [searchParams] = useSearchParams()
  const focusedId = entityType === 'person' ? searchParams.get('person') : null
  // Each navigation has its own key, so clicking the same person again re-opens their card.
  const { key: navKey } = useLocation()

  // People: link targets for the GM's Links form, and refreshing after a link change.
  const queryClient = useQueryClient()
  const { data: factions = [] } = useQuery({
    queryKey: factionKeys.list(gameId),
    queryFn: () => factionsApi.list(gameId),
    enabled: isGm && entityType === 'person',
  })
  const factionTargets = useMemo(() => factions.map(f => ({ id: f.id, name: f.name })), [factions])
  async function linkAction(fn: () => Promise<unknown>) {
    await fn()
    queryClient.invalidateQueries({ queryKey: ['people', gameId] })
    queryClient.invalidateQueries({ queryKey: factionKeys.list(gameId) })
    queryClient.invalidateQueries({ queryKey: factionKeys.detailRoot(gameId) })
    queryClient.invalidateQueries({ queryKey: factionKeys.graph(gameId) })
  }
  function linksSectionFor(entity: EntityDto) {
    if (!('links' in entity)) return undefined
    return (
      <EntityLinks
        gameId={gameId}
        selfId={entity.id}
        links={entity.links}
        targets={{
          factions: factionTargets,
          people: entities.filter(p => p.id !== entity.id).map(p => ({ id: p.id, name: p.name })),
        }}
        isGm={isGm}
        onCreate={body => linkAction(() => linksApi.create(gameId, body))}
        onUpdate={(linkId, body) => linkAction(() => linksApi.update(gameId, linkId, body))}
        onDelete={linkId => linkAction(() => linksApi.remove(gameId, linkId))}
      />
    )
  }

  const label = entityType === 'person' ? 'Person' : 'Place'
  const plural = entityType === 'person' ? 'people' : 'places'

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
  // entity still exists, so it's kept in the list and the form says what to redo on the card.
  async function handleCreate(e: React.FormEvent) {
    e.preventDefault()
    if (!createName.trim() || creating) return
    setCreating(true)
    setCreateError(null)
    let entity: EntityDto | null = null
    const failed: string[] = []
    try {
      entity = entityType === 'person'
        ? await api.createPerson(gameId, { name: createName.trim(), description: createDesc || null })
        : await api.createPlace(gameId, { name: createName.trim(), description: createDesc || null })

      if (createImage) {
        try {
          entity = entityType === 'person'
            ? await api.uploadPersonImage(gameId, entity.id, createImage)
            : await api.uploadPlaceImage(gameId, entity.id, createImage)
        } catch (err) {
          failed.push(`the picture (${err instanceof Error ? err.message : 'upload failed'})`)
        }
      }

      for (const clockId of createClockIds) {
        try {
          entity = entityType === 'person'
            ? await api.linkClockToPerson(gameId, entity.id, clockId)
            : await api.linkClockToPlace(gameId, entity.id, clockId)
        } catch {
          failed.push(`clock "${availableClocks.find(c => c.id === clockId)?.name ?? 'unknown'}"`)
        }
      }
    } catch {
      setCreateError(`Couldn't create the ${label.toLowerCase()}.`)
      return
    } finally {
      setCreating(false)
      if (entity) onEntitiesChanged(upsert(entities, entity))
    }

    if (failed.length > 0) {
      setCreateName('')
      setCreateDesc('')
      setCreateImage(null)
      setCreateClockIds([])
      setCreateError(`${label} added, but ${failed.join(' and ')} couldn't be attached. Add it from the card.`)
      return
    }
    resetCreate()
  }

  function makeCardProps(entity: EntityDto) {
    return {
      entity,
      entityType,
      gameId,
      isGm,
      currentUserId,
      gmUserId,
      availableClocks,
      onUpdate: (updated: EntityDto) => onEntitiesChanged(upsert(entities, updated)),
      onDelete: () => onEntitiesChanged(entities.filter(e => e.id !== entity.id)),
      onUploadImage: async (file: File) =>
        entityType === 'person'
          ? api.uploadPersonImage(gameId, entity.id, file)
          : api.uploadPlaceImage(gameId, entity.id, file),
      onDeleteImage: async () =>
        entityType === 'person'
          ? api.deletePersonImage(gameId, entity.id)
          : api.deletePlaceImage(gameId, entity.id),
      onToggleVisibility: async (isHidden: boolean) =>
        entityType === 'person'
          ? api.togglePersonVisibility(gameId, entity.id, isHidden)
          : api.togglePlaceVisibility(gameId, entity.id, isHidden),
      onAddNote: async (content: string, visibility: string): Promise<EntityNoteDto> => {
        const note = entityType === 'person'
          ? await api.addPersonNote(gameId, entity.id, { content, visibility })
          : await api.addPlaceNote(gameId, entity.id, { content, visibility })
        onEntitiesChanged(updateNote(entities, entity.id, notes => [...notes, note]))
        return note
      },
      onDeleteNote: async (noteId: string) => {
        entityType === 'person'
          ? await api.deletePersonNote(gameId, entity.id, noteId)
          : await api.deletePlaceNote(gameId, entity.id, noteId)
        onEntitiesChanged(updateNote(entities, entity.id, notes => notes.filter(n => n.id !== noteId)))
      },
      onLinkClock: async (clockId: string) =>
        entityType === 'person'
          ? api.linkClockToPerson(gameId, entity.id, clockId)
          : api.linkClockToPlace(gameId, entity.id, clockId),
      onUnlinkClock: async (clockId: string) =>
        entityType === 'person'
          ? api.unlinkClockFromPerson(gameId, entity.id, clockId)
          : api.unlinkClockFromPlace(gameId, entity.id, clockId),
      onEditSave: async (name: string, description: string | null) =>
        entityType === 'person'
          ? api.updatePerson(gameId, entity.id, { name, description })
          : api.updatePlace(gameId, entity.id, { name, description }),
    }
  }

  return (
    <div className="bg-hl-surface border border-hl-border rounded px-3 py-2.5">
      {/* No heading here: the People / Places tab above already names the list. */}
      {isGm && !showCreate && (
        <div className="flex justify-end mb-2">
          <button
            onClick={() => setShowCreate(true)}
            className="text-hl-gold text-[10px] hover:underline cursor-pointer"
          >
            ⊕ Add {label.toLowerCase()}
          </button>
        </div>
      )}

      {entities.length === 0 && !showCreate && (
        <div className="text-hl-border-mid text-[10px] text-center py-2">
          No {plural} yet.
        </div>
      )}

      {/* Create form */}
      {showCreate && (
        <form onSubmit={handleCreate} className="flex flex-col gap-2 bg-hl-inset border border-hl-border rounded px-3 py-2.5 mb-2">
          <div className="flex flex-col gap-0.5">
            <label className="text-hl-muted text-[9px] uppercase tracking-[1px]">Name</label>
            <input
              type="text"
              value={createName}
              onChange={e => setCreateName(e.target.value)}
              required
              autoFocus
              className="bg-hl-surface border border-hl-border rounded px-2 py-1 text-hl-text text-[11px] outline-none focus:border-hl-border-mid"
            />
          </div>
          <div className="flex flex-col gap-0.5">
            <label className="text-hl-muted text-[9px] uppercase tracking-[1px]">Description (optional)</label>
            <input
              type="text"
              value={createDesc}
              onChange={e => setCreateDesc(e.target.value)}
              className="bg-hl-surface border border-hl-border rounded px-2 py-1 text-hl-text text-[11px] outline-none focus:border-hl-border-mid"
            />
          </div>
          <div className="flex flex-col gap-0.5">
            <label className="text-hl-muted text-[9px] uppercase tracking-[1px]">Picture (optional)</label>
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
              <label className="text-hl-muted text-[9px] uppercase tracking-[1px]">Link clocks (optional)</label>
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
              {creating ? 'Adding…' : `Add ${label.toLowerCase()}`}
            </button>
            <button
              type="button"
              onClick={resetCreate}
              className="text-hl-muted text-[10px] hover:text-hl-text-2 cursor-pointer"
            >
              Cancel
            </button>
          </div>
        </form>
      )}

      {/* Entity list */}
      <div className="flex flex-col gap-2">
        {entities.map(entity => {
          const focused = entity.id === focusedId
          // A focused card is keyed by the navigation, so every click on it remounts it expanded.
          return (
            <EntityCard
              key={focused ? `${entity.id}:${navKey}` : entity.id}
              {...makeCardProps(entity)}
              linksSection={linksSectionFor(entity)}
              focused={focused}
            />
          )
        })}
      </div>
    </div>
  )
}
