// frontend/src/components/factions/FactionBadges.tsx
// Small round badges for the factions a person belongs to. Clicking one opens that faction.
import { useNavigate } from 'react-router-dom'
import type { FactionBadge } from '../../services/factions'

const FALLBACK = ['--hl-gold', '--hl-blue', '--hl-green', '--hl-purple', '--hl-red']

// A stable color per faction, so its letter badge looks the same everywhere.
function fallbackColor(id: string): string {
  let sum = 0
  for (const ch of id) sum += ch.charCodeAt(0)
  return `var(${FALLBACK[sum % FALLBACK.length]})`
}

export function FactionBadges({ gameId, factions }: { gameId: string; factions: FactionBadge[] }) {
  const navigate = useNavigate()
  if (factions.length === 0) return null
  return (
    <span className="inline-flex items-center gap-0.5">
      {factions.map(f => (
        <button
          key={f.id}
          type="button"
          title={f.name}
          aria-label={f.name}
          onClick={e => { e.stopPropagation(); navigate(`/game/${gameId}/factions/${f.id}`) }}
          className="w-4 h-4 rounded-full overflow-hidden shrink-0 cursor-pointer border border-hl-border"
        >
          {f.imageUrl ? (
            <img src={f.imageUrl} alt="" className="w-full h-full object-cover" />
          ) : (
            <span
              className="w-full h-full flex items-center justify-center text-[8px] font-semibold text-hl-bg"
              style={{ backgroundColor: fallbackColor(f.id) }}
            >
              {f.name.charAt(0).toUpperCase()}
            </span>
          )}
        </button>
      ))}
    </span>
  )
}
