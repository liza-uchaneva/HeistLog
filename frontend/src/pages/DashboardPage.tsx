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
          ? 'bg-[#2a2218] text-[#c8a96e] border-[#3a3020]'
          : 'bg-[#1a1a24] text-[#8888a0] border-[#2a2a35]'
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
    <div className="min-h-screen bg-[#0d0d0f]">
      {/* Top bar */}
      <div className="bg-[#13131c] border-b border-[#2a2a35] px-4 py-2.5 flex justify-between items-center">
        <span
          className="text-[#c8a96e] text-[13px] font-bold tracking-[2px]"
          style={{ fontFamily: 'Georgia, serif' }}
        >
          HeistLog
        </span>
        <div className="flex items-center gap-3 text-[11px]">
          <span className="text-[#6b6b7a]">{user?.displayName}</span>
          <button
            onClick={logout}
            className="text-[#c8a96e] hover:text-[#e8c88e] transition-colors cursor-pointer"
          >
            Sign out
          </button>
        </div>
      </div>

      {/* Body */}
      <div className="p-4 max-w-lg mx-auto">
        <div className="text-[#e8e8f0] text-sm font-semibold mb-3">Your Games</div>

        {isError && (
          <div className="text-[#6b6b7a] text-xs mb-3">Could not load games.</div>
        )}

        {isLoading && (
          <div className="text-[#6b6b7a] text-xs mb-3">Loading...</div>
        )}

        {/* Game list */}
        {games.length === 0 && !isLoading && !isError && (
          <div className="text-[#6b6b7a] text-xs mb-3">No games yet. Create one below.</div>
        )}

        {games.map((game) => (
          <button
            key={game.id}
            onClick={() => navigate(`/game/${game.id}`)}
            className="w-full text-left bg-[#1a1a24] border border-[#2a2a35] rounded px-3 py-2.5 mb-2 hover:border-[#3a3a4a] transition-colors"
          >
            <div className="flex justify-between items-center">
              <span className="text-[#e8e8f0] text-[12px] font-medium">{game.name}</span>
              <RoleBadge role={game.role} />
            </div>
            {game.description && (
              <div className="text-[#6b6b7a] text-[10px] mt-1">{game.description}</div>
            )}
          </button>
        ))}

        {/* Create game */}
        <form
          onSubmit={handleCreateGame}
          className="border border-dashed border-[#2a2a35] rounded px-3 py-2.5 mt-2"
        >
          <div className="text-[#6b6b7a] text-[11px] mb-2">New game</div>
          <input
            type="text"
            value={newGameName}
            onChange={(e) => setNewGameName(e.target.value)}
            placeholder="Game name..."
            className="w-full bg-[#13131c] border border-[#2a2a35] rounded text-[#c8c8d8] text-[11px] px-2 py-1.5 mb-2 placeholder-[#4a4a5a] outline-none focus:border-[#c8a96e]/40"
          />
          <button
            type="submit"
            disabled={creating || !newGameName.trim()}
            className="bg-[#c8a96e] text-[#0d0d0f] text-[11px] font-semibold px-3 py-1 rounded disabled:opacity-50 hover:bg-[#dbb97e] transition-colors"
          >
            {creating ? 'Creating...' : 'Create'}
          </button>
        </form>
      </div>
    </div>
  )
}
