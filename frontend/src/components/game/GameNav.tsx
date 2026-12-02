import { NavLink } from 'react-router-dom'

const linkBase = 'block rounded-full px-3 py-1 text-[10px] transition-colors cursor-pointer capitalize'
const active = 'bg-hl-gold-bg text-hl-gold border border-hl-gold-border'
const idle = 'text-hl-muted hover:text-hl-text-2'

// gameActive keeps "Game" highlighted on pages that belong to it (a faction's page).
export function GameNav({ gameId, sheetSection, gameActive }: { gameId: string; sheetSection?: 'characters' | 'crew'; gameActive?: boolean }) {
  const item = (to: string, label: string, opts?: { end?: boolean; disabled?: boolean; forceActive?: boolean }) =>
    opts?.disabled ? (
      <span key={label} className={`${linkBase} ${idle} opacity-40 cursor-default`} title="Coming soon">
        {label}
      </span>
    ) : (
      <NavLink key={label} to={to} end={opts?.end} className={({ isActive }) => `${linkBase} ${isActive || opts?.forceActive ? active : idle}`}>
        {label}
      </NavLink>
    )

  return (
    <nav className="flex flex-row gap-1 md:w-28 md:shrink-0 md:flex-col">
      {item(`/game/${gameId}`, 'Game', { end: true, forceActive: gameActive })}
      {item(`/game/${gameId}/characters`, 'Characters', { forceActive: sheetSection === 'characters' })}
      {item(`/game/${gameId}/crew`, 'Crew', { forceActive: sheetSection === 'crew' })}
      {item(`/game/${gameId}/map`, 'Map', { disabled: true })}
    </nav>
  )
}
