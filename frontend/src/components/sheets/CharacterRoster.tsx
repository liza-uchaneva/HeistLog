import { useState } from 'react'
import { Link } from 'react-router-dom'
import type { ParticipantDto } from '../../services/api'
import type { SheetInstanceSummaryDto } from '../../services/sheets'

interface CharacterRosterProps {
  gameId: string
  participants: ParticipantDto[]
  characters: SheetInstanceSummaryDto[]
  currentUserId: string
  isGm: boolean
  onDelete: (sheetId: string) => Promise<void>
}

export function CharacterRoster({ gameId, participants, characters, currentUserId, isGm, onDelete }: CharacterRosterProps) {
  const [confirmingId, setConfirmingId] = useState<string | null>(null)
  const [deletingId, setDeletingId] = useState<string | null>(null)

  async function handleDelete(sheetId: string) {
    setDeletingId(sheetId)
    try {
      await onDelete(sheetId)
      setConfirmingId(null)
    } finally {
      setDeletingId(null)
    }
  }

  return (
    <div className="grid grid-cols-2 gap-2 md:grid-cols-3">
      {participants.filter(p => p.role !== 'GM').map(p => {
        const character = characters.find(c => c.ownerId === p.userId)
        const isMine = p.userId === currentUserId
        const canDelete = isMine || isGm
        return (
          <div key={p.userId} className="flex flex-col gap-1 rounded border border-hl-border bg-hl-surface p-3">
            <div className="text-[11px] font-semibold text-hl-text">{p.displayName}</div>
            {character ? (
              <>
                <div className="text-[10px] text-hl-muted">{character.templateName}</div>
                <div className="mt-1 flex items-center gap-1">
                  <Link
                    to={`/game/${gameId}/sheets/${character.id}`}
                    className="rounded-full border border-hl-border px-3 py-0.5 text-[10px] text-hl-gold hover:text-hl-gold-light transition-colors cursor-pointer"
                  >
                    {isMine ? 'Edit' : 'View'}
                  </Link>
                  {canDelete && confirmingId !== character.id && (
                    <button
                      onClick={() => setConfirmingId(character.id)}
                      className="rounded-full px-2 py-0.5 text-[10px] text-hl-muted hover:text-hl-red transition-colors cursor-pointer"
                    >
                      delete
                    </button>
                  )}
                  {canDelete && confirmingId === character.id && (
                    <>
                      <button
                        onClick={() => handleDelete(character.id)}
                        disabled={deletingId === character.id}
                        className="rounded-full px-2 py-0.5 text-[10px] text-hl-red transition-colors cursor-pointer disabled:opacity-50"
                      >
                        {deletingId === character.id ? 'Deleting…' : 'confirm delete'}
                      </button>
                      <button
                        onClick={() => setConfirmingId(null)}
                        className="rounded-full px-2 py-0.5 text-[10px] text-hl-muted transition-colors cursor-pointer"
                      >
                        cancel
                      </button>
                    </>
                  )}
                </div>
              </>
            ) : (
              <div className="text-[10px] text-hl-subtle">No character yet</div>
            )}
          </div>
        )
      })}
    </div>
  )
}
