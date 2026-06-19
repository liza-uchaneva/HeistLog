// frontend/src/pages/DashboardPage.tsx
import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { useQueryClient } from '@tanstack/react-query'
import { useAuth } from '../hooks/useAuth'
import { useGames } from '../hooks/useGames'
import { api } from '../services/api'

function RoleBadge({ role }: { role: string }) {
  const isGm = role === 'GM'
  return (
    <span
      className={`text-[10px] px-1.5 py-0.5 rounded-full border ${
        isGm
          ? 'bg-hl-gold-bg text-hl-gold border-hl-gold-border'
          : 'bg-hl-surface text-hl-subtle border-hl-border'
      }`}
    >
      {role}
    </span>
  )
}

export function DashboardPage() {
  // useAuth().logout already calls POST /api/auth/logout, clears the query
  // cache via queryClient.clear(), and redirects to /login — no extra steps needed here.
  const { user, logout } = useAuth()
  const { games, isLoading, isError } = useGames()
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const [newGameName, setNewGameName] = useState('')
  const [creating, setCreating] = useState(false)

  async function handleCreateGame(e: React.FormEvent) {
    e.preventDefault()
    const name = newGameName.trim()
    if (!name) return
    setCreating(true)
    try {
      const game = await api.createGame(name)
      queryClient.invalidateQueries({ queryKey: ['games'] })
      navigate(`/game/${game.id}`)
    } finally {
      setCreating(false)
      setNewGameName('')
    }
  }

  return (
    <div className="min-h-screen bg-hl-bg">
      {/* Top bar */}
      <div className="bg-hl-inset border-b border-hl-border px-4 py-2.5 flex justify-between items-center">
        <span
          className="text-hl-gold text-[13px] font-bold tracking-[2px]"
          style={{ fontFamily: 'Georgia, serif' }}
        >
          HeistLog
        </span>
        <div className="flex items-center gap-3 text-[11px]">
          <span className="text-hl-muted">{user?.displayName}</span>
          <button
            onClick={logout}
            className="text-hl-gold hover:text-hl-gold-light transition-colors cursor-pointer"
          >
            Sign out
          </button>
        </div>
      </div>

      {/* Body */}
      <div className="p-4 max-w-lg mx-auto">
        <div className="text-hl-text text-sm font-semibold mb-3">Your Games</div>

        {isError && (
          <div className="text-hl-muted text-xs mb-3">Could not load games.</div>
        )}

        {isLoading && (
          <div className="text-hl-muted text-xs mb-3">Loading...</div>
        )}

        {/* Game list */}
        {games.length === 0 && !isLoading && !isError && (
          <div className="text-hl-muted text-xs mb-3">No games yet. Create one below.</div>
        )}

        {games.map((game) => (
          <button
            key={game.id}
            onClick={() => navigate(`/game/${game.id}`)}
            className="w-full text-left bg-hl-surface border border-hl-border rounded px-3 py-2.5 mb-2 hover:border-hl-border-mid transition-colors"
          >
            <div className="flex justify-between items-center">
              <span className="text-hl-text text-[12px] font-medium">{game.name}</span>
              <RoleBadge role={game.role} />
            </div>
            {game.description && (
              <div className="text-hl-muted text-[10px] mt-1">{game.description}</div>
            )}
          </button>
        ))}

        {/* Create game */}
        <form
          onSubmit={handleCreateGame}
          className="border border-dashed border-hl-border rounded px-3 py-2.5 mt-2"
        >
          <div className="text-hl-muted text-[11px] mb-2">New game</div>
          <input
            type="text"
            value={newGameName}
            onChange={(e) => setNewGameName(e.target.value)}
            placeholder="Game name..."
            className="w-full bg-hl-inset border border-hl-border rounded text-hl-text-3 text-[11px] px-2 py-1.5 mb-2 placeholder-hl-icon outline-none focus:border-hl-gold/40"
          />
          <button
            type="submit"
            disabled={creating || !newGameName.trim()}
            className="bg-hl-gold text-hl-bg text-[11px] font-semibold px-3 py-1 rounded disabled:opacity-50 hover:bg-hl-gold-mid transition-colors"
          >
            {creating ? 'Creating...' : 'Create'}
          </button>
        </form>
      </div>
    </div>
  )
}
