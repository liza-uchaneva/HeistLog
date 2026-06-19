// frontend/src/components/EntityCard.tsx
import { useState } from 'react'
import type { PersonDto, PlaceDto, EntityNoteDto, ClockDto } from '../services/api'
import { ClockFace } from './ClockFace'
import { EntityImageModal } from './EntityImageModal'

type EntityDto = PersonDto | PlaceDto

interface EntityCardProps {
  entity: EntityDto
  entityType: 'person' | 'place'
  gameId: string
  isGm: boolean
  currentUserId: string
  availableClocks: ClockDto[]
  onUpdate: (updated: EntityDto) => void
  onDelete: () => void
  onUploadImage: (file: File) => Promise<EntityDto>
  onDeleteImage: () => Promise<EntityDto>
  onToggleVisibility: (isHidden: boolean) => Promise<EntityDto>
  onAddNote: (content: string, visibility: string) => Promise<EntityNoteDto>
  onDeleteNote: (noteId: string) => Promise<void>
  onLinkClock: (clockId: string) => Promise<EntityDto>
  onUnlinkClock: (clockId: string) => Promise<EntityDto>
  onEditSave: (name: string, description: string | null) => Promise<EntityDto>
}

const VISIBILITY_TINT: Record<string, string> = {
  Public: 'bg-hl-surface border-hl-border',
  GmOnly: 'bg-hl-red-bg border-hl-red-border',
  Personal: 'bg-hl-entity-bg border-hl-entity-border',
}

const VISIBILITY_LABEL: Record<string, string> = {
  Public: 'Public',
  GmOnly: 'GM only',
  Personal: 'Personal (you)',
}

export function EntityCard({
  entity, entityType, isGm, currentUserId, availableClocks,
  onUpdate, onDelete, onUploadImage, onDeleteImage, onToggleVisibility,
  onAddNote, onDeleteNote, onLinkClock, onUnlinkClock, onEditSave,
}: EntityCardProps) {
  const [expanded, setExpanded] = useState(false)
  const [editing, setEditing] = useState(false)
  const [editName, setEditName] = useState(entity.name)
  const [editDesc, setEditDesc] = useState(entity.description ?? '')
  const [noteContent, setNoteContent] = useState('')
  const [noteVisibility, setNoteVisibility] = useState<'Public' | 'GmOnly' | 'Personal'>('Public')
  const [showLinkPicker, setShowLinkPicker] = useState(false)
  const [showModal, setShowModal] = useState(false)

  const unlinkedClocks = availableClocks.filter(
    c => !entity.linkedClocks.some(lc => lc.id === c.id)
  )

  const canOpenModal = !!entity.imageUrl || isGm

  async function handleEditSave(ev: React.FormEvent) {
    ev.preventDefault()
    const updated = await onEditSave(editName, editDesc || null)
    onUpdate(updated)
    setEditing(false)
  }

  async function handleAddNote(ev: React.FormEvent) {
    ev.preventDefault()
    if (!noteContent.trim()) return
    await onAddNote(noteContent.trim(), noteVisibility)
    setNoteContent('')
  }

  async function handleLinkClock(clockId: string) {
    const updated = await onLinkClock(clockId)
    onUpdate(updated)
    setShowLinkPicker(false)
  }

  async function handleUnlinkClock(clockId: string) {
    const updated = await onUnlinkClock(clockId)
    onUpdate(updated)
  }

  async function handleToggleVisibility() {
    const updated = await onToggleVisibility(!entity.isHiddenFromPlayers)
    onUpdate(updated)
  }

  const isHidden = entity.isHiddenFromPlayers
  const cardBorder = isHidden
    ? 'border border-dashed border-hl-entity-hidden opacity-70'
    : 'border border-hl-border'

  return (
    <>
      <div className={`rounded ${cardBorder} bg-hl-surface`}>
        {/* collapsed header */}
        <div
          className="flex items-start gap-2.5 px-3 py-2.5 cursor-pointer"
          onClick={() => { if (!editing) setExpanded(e => !e) }}
        >
          {/* Thumbnail */}
          <div
            className={`w-[52px] h-[52px] rounded shrink-0 flex items-center justify-center overflow-hidden ${
              canOpenModal ? 'cursor-pointer' : ''
            }`}
            onClick={e => { e.stopPropagation(); if (canOpenModal) setShowModal(true) }}
          >
            {entity.imageUrl ? (
              <img src={entity.imageUrl} alt={entity.name} className="w-full h-full object-cover object-top rounded" />
            ) : isGm ? (
              <div className="w-full h-full border border-dashed border-hl-border-mid rounded flex items-center justify-center text-hl-border-mid text-lg hover:border-hl-gold hover:text-hl-gold transition-colors">
                +
              </div>
            ) : (
              <div className="w-full h-full bg-hl-inset rounded flex items-center justify-center text-hl-border-mid text-xs">
                ◯
              </div>
            )}
          </div>

          {/* Text area */}
          <div className="flex-1 min-w-0">
            <div className="flex items-center gap-2">
              <span className="text-hl-text text-[12px] font-medium truncate">{entity.name}</span>
              {isHidden && (
                <span className="text-[9px] px-1 py-0.5 bg-hl-red-bg border border-hl-red-border text-hl-red rounded">
                  hidden
                </span>
              )}
            </div>
            {entity.description && (
              <div className="text-hl-muted text-[10px] truncate mt-0.5">{entity.description}</div>
            )}
            <div className="flex flex-wrap gap-1 mt-1">
              {entity.linkedClocks.map(lc => (
                <span key={lc.id} className="inline-flex items-center gap-1 bg-hl-inset border border-hl-border rounded px-1.5 py-0.5 text-[10px] text-hl-text-2">
                  <ClockFace
                    segmentCount={lc.segmentCount}
                    currentValue={lc.currentValue}
                    size={14}
                    color={lc.isTemporary ? 'var(--hl-blue)' : 'var(--hl-gold)'}
                  />
                  {lc.name} {lc.currentValue}/{lc.segmentCount}
                </span>
              ))}
            </div>
          </div>

          {/* Note count + chevron */}
          <div className="flex items-center gap-2 shrink-0 text-[10px] text-hl-muted">
            {entity.notes.length > 0 && <span>{entity.notes.length} notes</span>}
            <span>{expanded ? '▲' : '▼'}</span>
          </div>
        </div>

        {/* expanded body */}
        {expanded && (
          <div className="border-t border-hl-border px-3 py-2.5 flex flex-col gap-3">
            {/* GM action bar */}
            {isGm && !editing && (
              <div className="flex gap-2 text-[10px]">
                <button
                  onClick={() => { setEditName(entity.name); setEditDesc(entity.description ?? ''); setEditing(true) }}
                  className="text-hl-text-2 hover:text-hl-text transition-colors cursor-pointer"
                >
                  Edit
                </button>
                <button
                  onClick={handleToggleVisibility}
                  className="text-hl-text-2 hover:text-hl-text transition-colors cursor-pointer"
                >
                  {isHidden ? 'Show' : 'Hide'}
                </button>
                <button
                  onClick={() => { if (confirm(`Delete this ${entityType}?`)) onDelete() }}
                  className="text-hl-text-2 hover:text-red-400 transition-colors cursor-pointer"
                >
                  Delete
                </button>
              </div>
            )}

            {/* Edit form */}
            {editing && (
              <form onSubmit={handleEditSave} className="flex flex-col gap-2 bg-hl-inset border border-hl-border rounded px-3 py-2.5">
                <div className="flex flex-col gap-0.5">
                  <label className="text-hl-muted text-[9px] uppercase tracking-[1px]">Name</label>
                  <input
                    type="text"
                    value={editName}
                    onChange={e => setEditName(e.target.value)}
                    required
                    className="bg-hl-surface border border-hl-border rounded px-2 py-1 text-hl-text text-[11px] outline-none focus:border-hl-border-mid"
                  />
                </div>
                <div className="flex flex-col gap-0.5">
                  <label className="text-hl-muted text-[9px] uppercase tracking-[1px]">Description</label>
                  <textarea
                    value={editDesc}
                    onChange={e => setEditDesc(e.target.value)}
                    rows={3}
                    className="bg-hl-surface border border-hl-border rounded px-2 py-1 text-hl-text text-[11px] outline-none focus:border-hl-border-mid resize-none"
                  />
                </div>
                <div className="flex gap-2">
                  <button
                    type="submit"
                    className="bg-hl-gold-bg border border-hl-gold-border text-hl-gold text-[10px] px-3 py-1 rounded hover:bg-hl-gold-border cursor-pointer"
                  >
                    Save
                  </button>
                  <button
                    type="button"
                    onClick={() => setEditing(false)}
                    className="text-hl-muted text-[10px] hover:text-hl-text-2 cursor-pointer"
                  >
                    Cancel
                  </button>
                </div>
              </form>
            )}

            {/* Full description (when not editing) */}
            {!editing && entity.description && (
              <div className="text-hl-text-2 text-[11px] leading-relaxed">{entity.description}</div>
            )}

            {/* Linked clocks */}
            <div>
              <div className="text-hl-muted text-[9px] uppercase tracking-[1px] mb-1.5">Linked Clocks</div>
              <div className="flex flex-wrap gap-1.5">
                {entity.linkedClocks.map(lc => (
                  <div key={lc.id} className="flex flex-col items-center gap-1 bg-hl-inset border border-hl-border rounded px-2 py-1.5">
                    <ClockFace
                      segmentCount={lc.segmentCount}
                      currentValue={lc.currentValue}
                      size={48}
                      color={lc.isTemporary ? 'var(--hl-blue)' : 'var(--hl-gold)'}
                    />
                    <span className="text-hl-text-2 text-[9px]">{lc.name} {lc.currentValue}/{lc.segmentCount}</span>
                    {isGm && (
                      <button
                        onClick={() => handleUnlinkClock(lc.id)}
                        className="text-hl-border-mid hover:text-red-400 text-[9px] cursor-pointer"
                      >
                        ✕
                      </button>
                    )}
                  </div>
                ))}
                {isGm && !showLinkPicker && unlinkedClocks.length > 0 && (
                  <button
                    onClick={() => setShowLinkPicker(true)}
                    className="text-hl-gold text-[10px] hover:underline cursor-pointer"
                  >
                    + Link Clock
                  </button>
                )}
                {isGm && showLinkPicker && (
                  <div className="flex flex-wrap gap-1">
                    {unlinkedClocks.map(c => (
                      <button
                        key={c.id}
                        onClick={() => handleLinkClock(c.id)}
                        className="bg-hl-inset border border-hl-border text-hl-text-2 text-[10px] px-2 py-0.5 rounded hover:border-hl-gold hover:text-hl-gold cursor-pointer"
                      >
                        {c.name}
                      </button>
                    ))}
                    <button
                      onClick={() => setShowLinkPicker(false)}
                      className="text-hl-muted text-[10px] hover:text-hl-text-2 cursor-pointer"
                    >
                      Cancel
                    </button>
                  </div>
                )}
              </div>
            </div>

            {/* Notes */}
            <div>
              <div className="text-hl-muted text-[9px] uppercase tracking-[1px] mb-1.5">Notes</div>
              {entity.notes.length === 0 && (
                <div className="text-hl-border-mid text-[10px]">No notes yet.</div>
              )}
              <div className="flex flex-col gap-1.5">
                {entity.notes.map(note => (
                  <div
                    key={note.id}
                    className={`border rounded px-2.5 py-2 ${VISIBILITY_TINT[note.visibility] ?? VISIBILITY_TINT.Public}`}
                  >
                    <div className="flex justify-between items-start gap-2">
                      <div className="flex-1">
                        <div className="text-[9px] text-hl-muted mb-0.5">
                          {VISIBILITY_LABEL[note.visibility] ?? note.visibility} · {note.authorDisplayName}
                        </div>
                        <div className="text-hl-text text-[11px] leading-relaxed">{note.content}</div>
                      </div>
                      {(note.authorId === currentUserId || (isGm && note.visibility === 'GmOnly')) && (
                        <button
                          onClick={() => onDeleteNote(note.id)}
                          className="text-hl-border-mid hover:text-red-400 text-[10px] shrink-0 cursor-pointer"
                        >
                          ✕
                        </button>
                      )}
                    </div>
                  </div>
                ))}
              </div>

              {/* Add note form */}
              <form onSubmit={handleAddNote} className="mt-2 flex gap-1.5 items-end">
                <input
                  type="text"
                  value={noteContent}
                  onChange={e => setNoteContent(e.target.value)}
                  placeholder="Add a note…"
                  className="flex-1 bg-hl-inset border border-hl-border rounded px-2 py-1 text-hl-text text-[10px] outline-none focus:border-hl-border-mid placeholder-hl-border-mid"
                />
                <select
                  value={noteVisibility}
                  onChange={e => setNoteVisibility(e.target.value as 'Public' | 'GmOnly' | 'Personal')}
                  className="bg-hl-inset border border-hl-border rounded px-1.5 py-1 text-hl-text-2 text-[10px] outline-none"
                >
                  <option value="Public">Public</option>
                  {isGm && <option value="GmOnly">GM only</option>}
                  <option value="Personal">Personal</option>
                </select>
                <button
                  type="submit"
                  className="bg-hl-gold-bg border border-hl-gold-border text-hl-gold text-[10px] px-2.5 py-1 rounded hover:bg-hl-gold-border cursor-pointer"
                >
                  Add
                </button>
              </form>
            </div>
          </div>
        )}
      </div>

      {showModal && (
        <EntityImageModal
          imageUrl={entity.imageUrl}
          entityName={entity.name}
          isGm={isGm}
          onUpload={async (file) => {
            const updated = await onUploadImage(file)
            onUpdate(updated)
          }}
          onRemove={async () => {
            const updated = await onDeleteImage()
            onUpdate(updated)
          }}
          onClose={() => setShowModal(false)}
        />
      )}
    </>
  )
}
