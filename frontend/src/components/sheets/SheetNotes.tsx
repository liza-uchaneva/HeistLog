import { useState } from 'react'
import type { EntityNoteDto } from '../../services/api'

const VISIBILITY_TINT: Record<string, string> = {
  Public: 'bg-hl-surface border-hl-border',
  Personal: 'bg-hl-entity-bg border-hl-entity-border',
}
const VISIBILITY_LABEL: Record<string, string> = {
  Public: 'Public',
  Personal: 'Personal (you)',
}

interface SheetNotesProps {
  notes: EntityNoteDto[]
  currentUserId: string
  isGm: boolean
  onAddNote: (content: string, visibility: 'Public' | 'Personal') => Promise<void>
  onDeleteNote: (noteId: string) => Promise<void>
}

export function SheetNotes({ notes, currentUserId, isGm, onAddNote, onDeleteNote }: SheetNotesProps) {
  const [noteContent, setNoteContent] = useState('')
  const [noteVisibility, setNoteVisibility] = useState<'Public' | 'Personal'>('Public')
  const [busy, setBusy] = useState(false)

  async function handleAddNote(ev: React.FormEvent) {
    ev.preventDefault()
    if (!noteContent.trim() || busy) return
    setBusy(true)
    try {
      await onAddNote(noteContent.trim(), noteVisibility)
      setNoteContent('')
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="mt-4 border-t border-hl-border pt-3">
      <div className="text-hl-muted text-[9px] uppercase tracking-[1px] mb-1.5">Notes</div>
      {notes.length === 0 && (
        <div className="text-hl-border-mid text-[10px]">No notes yet.</div>
      )}
      <div className="flex flex-col gap-1.5">
        {notes.map(note => (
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
              {(note.authorId === currentUserId || isGm) && (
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
          onChange={e => setNoteVisibility(e.target.value as 'Public' | 'Personal')}
          className="bg-hl-inset border border-hl-border rounded px-1.5 py-1 text-hl-text-2 text-[10px] outline-none"
        >
          <option value="Public">Public</option>
          <option value="Personal">Personal</option>
        </select>
        <button
          type="submit"
          disabled={busy}
          className="bg-hl-gold-bg border border-hl-gold-border text-hl-gold text-[10px] px-2.5 py-1 rounded hover:bg-hl-gold-border cursor-pointer disabled:opacity-50"
        >
          Add
        </button>
      </form>
    </div>
  )
}
