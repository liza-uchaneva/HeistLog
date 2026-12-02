// frontend/src/components/factions/FactionRelationships.tsx
// Two columns: how this faction sees each other faction (GM edits here), and how each other
// faction sees this one (edited on that faction's page).
import { Link } from 'react-router-dom'
import type { FactionRelationDto } from '../../services/factions'
import { StatusBadge } from './StatusBadge'
import { StatusPicker } from './StatusPicker'

interface FactionRelationshipsProps {
  gameId: string
  outgoing: FactionRelationDto[]
  incoming: FactionRelationDto[]
  isGm: boolean
  onSet: (otherFactionId: string, value: number) => Promise<void>
}

export function FactionRelationships({ gameId, outgoing, incoming, isGm, onSet }: FactionRelationshipsProps) {
  if (outgoing.length === 0 && incoming.length === 0) {
    return (
      <div>
        <div className="text-hl-muted text-[9px] uppercase tracking-[1px] mb-1.5">Relationships</div>
        <div className="text-hl-border-mid text-[10px]">No other factions yet.</div>
      </div>
    )
  }

  const name = (r: FactionRelationDto) => (
    <Link
      to={`/game/${gameId}/factions/${r.factionId}`}
      className={`text-[10px] truncate hover:underline ${r.isHiddenFromPlayers ? 'text-hl-muted' : 'text-hl-text-2'}`}
    >
      {r.name}
      {r.isHiddenFromPlayers && <span className="text-hl-red text-[9px]"> (hidden)</span>}
    </Link>
  )

  return (
    <div className="grid gap-4 md:grid-cols-2">
      <div>
        <div className="text-hl-muted text-[9px] uppercase tracking-[1px] mb-1.5">How they see others</div>
        <div className="flex flex-col gap-1">
          {outgoing.map(r => (
            <div key={r.factionId} className={`flex items-center justify-between gap-2 ${r.isHiddenFromPlayers ? 'opacity-70' : ''}`}>
              {name(r)}
              {isGm ? <StatusPicker value={r.value} onChange={v => onSet(r.factionId, v)} /> : <StatusBadge value={r.value} />}
            </div>
          ))}
        </div>
      </div>
      <div>
        <div className="text-hl-muted text-[9px] uppercase tracking-[1px] mb-1.5">How others see them</div>
        <div className="flex flex-col gap-1">
          {incoming.map(r => (
            <div key={r.factionId} className={`flex items-center justify-between gap-2 min-h-5 ${r.isHiddenFromPlayers ? 'opacity-70' : ''}`}>
              {name(r)}
              <StatusBadge value={r.value} />
            </div>
          ))}
        </div>
      </div>
    </div>
  )
}
