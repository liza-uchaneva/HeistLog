// frontend/src/components/EntityList.tsx
import { useState } from 'react'
import { api } from '../services/api'
import type { PersonDto, PlaceDto, ClockDto, EntityNoteDto } from '../services/api'
import { EntityCard } from './EntityCard'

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

  const label = entityType === 'person' ? 'Person' : 'Place'

  async function handleCreate(e: React.FormEvent) {
    e.preventDefault()
    if (!createName.trim()) return
    const created = entityType === 'person'
      ? await api.createPerson(gameId, { name: createName.trim(), description: createDesc || null })
      : await api.createPlace(gameId, { name: createName.trim(), description: createDesc || null })
    onEntitiesChanged([...entities, created])
    setCreateName('')
    setCreateDesc('')
    setShowCreate(false)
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
      <div className="flex justify-between items-center mb-2">
        <div className="text-hl-muted text-[10px] tracking-[1px] uppercase">
          {label}s
        </div>
        {isGm && !showCreate && (
          <button
            onClick={() => setShowCreate(true)}
            className="text-hl-gold text-[10px] hover:underline cursor-pointer"
          >
            ⊕ Add {label}
          </button>
        )}
      </div>

      {entities.length === 0 && !showCreate && (
        <div className="text-hl-border-mid text-[10px] text-center py-2">
          No {label.toLowerCase()}s yet.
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
          <div className="flex gap-2">
            <button
              type="submit"
              className="bg-hl-gold-bg border border-hl-gold-border text-hl-gold text-[10px] px-3 py-1 rounded hover:bg-hl-gold-border cursor-pointer"
            >
              Add {label}
            </button>
            <button
              type="button"
              onClick={() => setShowCreate(false)}
              className="text-hl-muted text-[10px] hover:text-hl-text-2 cursor-pointer"
            >
              Cancel
            </button>
          </div>
        </form>
      )}

      {/* Entity list */}
      <div className="flex flex-col gap-2">
        {entities.map(entity => (
          <EntityCard key={entity.id} {...makeCardProps(entity)} />
        ))}
      </div>
    </div>
  )
}
