// frontend/src/components/factions/FactionMembers.tsx
import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import type { PersonDto } from '../../services/api'
import type { FactionMemberDto } from '../../services/factions'

interface FactionMembersProps {
  gameId: string
  members: FactionMemberDto[]
  people: PersonDto[]
  isGm: boolean
  onAdd: (personId: string) => Promise<void>
  onRemove: (personId: string) => Promise<void>
  onToggleHidden: (personId: string, hidden: boolean) => Promise<void>
}

export function FactionMembers({ gameId, members, people, isGm, onAdd, onRemove, onToggleHidden }: FactionMembersProps) {
  const navigate = useNavigate()
  const [picking, setPicking] = useState(false)
  const candidates = people.filter(p => !members.some(m => m.personId === p.id))

  return (
    <div>
      <div className="text-hl-muted text-[9px] uppercase tracking-[1px] mb-1.5">Members</div>
      {members.length === 0 && <div className="text-hl-border-mid text-[10px] mb-1">No members yet.</div>}
      <div className="flex flex-wrap gap-1.5">
        {members.map(m => (
          <div
            key={m.personId}
            className={`flex items-center gap-1.5 bg-hl-inset rounded pl-1 pr-1.5 py-1 ${
              m.isHiddenFromPlayers || m.isMembershipHidden
                ? 'border border-dashed border-hl-entity-hidden opacity-70'
                : 'border border-hl-border'
            }`}
            title={m.isMembershipHidden ? 'Membership hidden from players' : undefined}
          >
            <button
              type="button"
              onClick={() => navigate(`/game/${gameId}?tab=people`)}
              className="flex items-center gap-1.5 cursor-pointer"
              title="Open People"
            >
              {m.imageUrl ? (
                <img src={m.imageUrl} alt="" className="w-6 h-6 object-cover object-top rounded" />
              ) : (
                <span className="w-6 h-6 rounded bg-hl-surface text-hl-muted text-[10px] flex items-center justify-center">
                  {m.name.charAt(0).toUpperCase()}
                </span>
              )}
              <span className="text-hl-text-2 text-[10px]">{m.name}</span>
            </button>
            {isGm && (
              <button
                type="button"
                onClick={() => onToggleHidden(m.personId, !m.isMembershipHidden)}
                aria-label={m.isMembershipHidden ? 'Show membership to players' : 'Hide membership from players'}
                title={m.isMembershipHidden ? 'Show membership to players' : 'Hide membership from players'}
                className={`text-[10px] cursor-pointer ${m.isMembershipHidden ? 'text-hl-red' : 'text-hl-border-mid hover:text-hl-text-2'}`}
              >
                {m.isMembershipHidden ? '⊘' : '👁'}
              </button>
            )}
            {isGm && (
              <button
                type="button"
                onClick={() => onRemove(m.personId)}
                aria-label={`Remove ${m.name}`}
                className="text-hl-border-mid hover:text-red-400 text-[9px] cursor-pointer"
              >
                ✕
              </button>
            )}
          </div>
        ))}
      </div>
      {isGm && !picking && candidates.length > 0 && (
        <button
          type="button"
          onClick={() => setPicking(true)}
          className="mt-1.5 text-hl-gold text-[10px] hover:underline cursor-pointer"
        >
          + Link person
        </button>
      )}
      {isGm && picking && (
        <div className="mt-1.5 flex flex-wrap gap-1">
          {candidates.map(p => (
            <button
              key={p.id}
              type="button"
              onClick={async () => { await onAdd(p.id); setPicking(false) }}
              className="bg-hl-inset border border-hl-border text-hl-text-2 text-[10px] px-2 py-0.5 rounded hover:border-hl-gold hover:text-hl-gold cursor-pointer"
            >
              {p.name}
            </button>
          ))}
          <button
            type="button"
            onClick={() => setPicking(false)}
            className="text-hl-muted text-[10px] hover:text-hl-text-2 cursor-pointer"
          >
            Cancel
          </button>
        </div>
      )}
    </div>
  )
}
