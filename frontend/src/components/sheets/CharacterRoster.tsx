import { Link } from 'react-router-dom'
import type { ParticipantDto } from '../../services/api'
import type { SheetInstanceSummaryDto } from '../../services/sheets'

interface CharacterRosterProps {
  gameId: string
  participants: ParticipantDto[]
  characters: SheetInstanceSummaryDto[]
  currentUserId: string
}

export function CharacterRoster({ gameId, participants, characters, currentUserId }: CharacterRosterProps) {
  return (
    <div className="grid grid-cols-2 gap-2 md:grid-cols-3">
      {participants.map(p => {
        const character = characters.find(c => c.ownerId === p.userId)
        const isMine = p.userId === currentUserId
        return (
          <div key={p.userId} className="flex flex-col gap-1 rounded border border-hl-border bg-hl-surface p-3">
            <div className="text-[11px] font-semibold text-hl-text">{p.displayName}</div>
            {character ? (
              <>
                <div className="text-[10px] text-hl-muted">{character.templateName}</div>
                <Link
                  to={`/game/${gameId}/sheets/${character.id}`}
                  className="mt-1 self-start rounded-full border border-hl-border px-3 py-0.5 text-[10px] text-hl-gold hover:text-hl-gold-light transition-colors cursor-pointer"
                >
                  {isMine ? 'Edit' : 'View'}
                </Link>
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
