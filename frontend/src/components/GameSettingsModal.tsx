// frontend/src/components/GameSettingsModal.tsx
import { useState, useEffect } from 'react'
import type { GameDetailDto } from '../services/api'
import { api } from '../services/api'

interface GameSettingsModalProps {
  game: GameDetailDto
  isGm: boolean
  currentUserId: string
  onClose: () => void
  onGameDeleted: () => void
  onGameLeft: () => void
  onPlayerRemoved: (userId: string) => void
  onGameUpdated: (updated: GameDetailDto) => void
}

function RoleBadge({ role }: { role: string }) {
  const isGm = role === 'GM'
  return (
    <span className={`text-[10px] px-1.5 py-0.5 rounded-full border shrink-0 ${
      isGm
        ? 'bg-[#2a2218] text-[#c8a96e] border-[#3a3020]'
        : 'bg-[#1a1a24] text-[#8888a0] border-[#2a2a35]'
    }`}>
      {role}
    </span>
  )
}

export function GameSettingsModal({
  game, isGm, currentUserId, onClose, onGameDeleted, onGameLeft, onPlayerRemoved, onGameUpdated,
}: GameSettingsModalProps) {
  const [editName, setEditName] = useState(game.name)
  const [editDescription, setEditDescription] = useState(game.description ?? '')
  const [saving, setSaving] = useState(false)
  const [working, setWorking] = useState(false)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    function onKey(e: KeyboardEvent) {
      if (e.key === 'Escape') onClose()
    }
    document.addEventListener('keydown', onKey)
    return () => document.removeEventListener('keydown', onKey)
  }, [onClose])

  async function handleSave() {
    if (!editName.trim() || saving) return
    setSaving(true)
    setError(null)
    try {
      const updated = await api.updateGame(game.id, {
        name: editName.trim(),
        description: editDescription.trim() || null,
      })
      onGameUpdated(updated)
    } catch {
      setError('Failed to save. Please try again.')
    } finally {
      setSaving(false)
    }
  }

  async function handleRemovePlayer(userId: string, displayName: string) {
    if (!window.confirm(`Remove ${displayName} from the game?`)) return
    setWorking(true)
    setError(null)
    try {
      await api.removeParticipant(game.id, userId)
      onPlayerRemoved(userId)
    } catch {
      setError('Failed to remove player. Please try again.')
    } finally {
      setWorking(false)
    }
  }

  async function handleDeleteGame() {
    if (!window.confirm(`Delete "${game.name}"? All clocks, people, and places will be permanently deleted.`)) return
    setWorking(true)
    setError(null)
    try {
      await api.deleteGame(game.id)
      onGameDeleted()
    } catch {
      setError('Failed to delete game. Please try again.')
    } finally {
      setWorking(false)
    }
  }

  async function handleLeaveGame() {
    if (!window.confirm(`Leave "${game.name}"?`)) return
    setWorking(true)
    setError(null)
    try {
      await api.leaveGame(game.id)
      onGameLeft()
    } catch {
      setError('Failed to leave game. Please try again.')
    } finally {
      setWorking(false)
    }
  }

  return (
    <div
      className="fixed inset-0 z-50 flex items-center justify-center bg-black/80"
      onClick={onClose}
    >
      <div
        className="bg-[#1a1a24] border border-[#2a2a35] rounded-lg w-full max-w-sm mx-4"
        onClick={e => e.stopPropagation()}
      >
        {/* Header */}
        <div className="flex items-center justify-between px-4 py-3 border-b border-[#2a2a35]">
          <span className="text-[#e8e8f0] text-[13px] font-medium">Game Settings</span>
          <button
            onClick={onClose}
            className="text-[#6b6b7a] hover:text-[#e8e8f0] text-[16px] leading-none cursor-pointer transition-colors"
          >
            ✕
          </button>
        </div>

        <div className="flex flex-col p-4 gap-4">
          {isGm ? (
            <>
              {/* Edit game */}
              <div>
                <div className="text-[#6b6b7a] text-[9px] tracking-[1px] uppercase mb-2">Edit game</div>
                <div className="flex flex-col gap-2">
                  <input
                    value={editName}
                    onChange={e => setEditName(e.target.value)}
                    maxLength={200}
                    placeholder="Game name"
                    className="bg-[#13131c] border border-[#2a2a35] rounded text-[#e8e8f0] text-[12px] px-2 py-1.5 outline-none focus:border-[#3a3a4a]"
                  />
                  <textarea
                    value={editDescription}
                    onChange={e => setEditDescription(e.target.value)}
                    placeholder="Description (optional)"
                    rows={2}
                    className="bg-[#13131c] border border-[#2a2a35] rounded text-[#e8e8f0] text-[12px] px-2 py-1.5 outline-none focus:border-[#3a3a4a] resize-none"
                  />
                  <button
                    onClick={handleSave}
                    disabled={saving || !editName.trim()}
                    className="self-end bg-[#2a2218] border border-[#3a3020] text-[#c8a96e] text-[11px] px-3 py-1 rounded hover:bg-[#3a3020] disabled:opacity-50 cursor-pointer"
                  >
                    {saving ? 'Saving…' : 'Save'}
                  </button>
                </div>
              </div>

              {/* Players */}
              <div>
                <div className="text-[#6b6b7a] text-[9px] tracking-[1px] uppercase mb-2">Players</div>
                <div className="flex flex-col gap-1.5">
                  {game.participants.map(p => (
                    <div key={p.userId} className="flex items-center justify-between gap-2">
                      <span className="text-[#e8e8f0] text-[11px] truncate">{p.displayName}</span>
                      <div className="flex items-center gap-1.5 shrink-0">
                        <RoleBadge role={p.role} />
                        {p.userId !== currentUserId && (
                          <button
                            onClick={() => handleRemovePlayer(p.userId, p.displayName)}
                            disabled={working}
                            className="text-[#3a3a4a] hover:text-[#c87070] text-[12px] leading-none disabled:opacity-50 cursor-pointer transition-colors"
                            title={`Remove ${p.displayName}`}
                          >
                            ✕
                          </button>
                        )}
                      </div>
                    </div>
                  ))}
                </div>
              </div>

              {/* Danger zone */}
              <div className="border-t border-[#2a2a35] pt-3">
                <button
                  onClick={handleDeleteGame}
                  disabled={working}
                  className="text-[#c87070] text-[11px] hover:text-red-400 disabled:opacity-50 cursor-pointer transition-colors"
                >
                  Delete game
                </button>
              </div>
            </>
          ) : (
            <>
              {/* Players — read only */}
              <div>
                <div className="text-[#6b6b7a] text-[9px] tracking-[1px] uppercase mb-2">Players</div>
                <div className="flex flex-col gap-1.5">
                  {game.participants.map(p => (
                    <div key={p.userId} className="flex items-center justify-between gap-2">
                      <span className="text-[#e8e8f0] text-[11px] truncate">{p.displayName}</span>
                      <RoleBadge role={p.role} />
                    </div>
                  ))}
                </div>
              </div>

              {/* Leave game */}
              <div className="border-t border-[#2a2a35] pt-3">
                <button
                  onClick={handleLeaveGame}
                  disabled={working}
                  className="text-[#c87070] text-[11px] hover:text-red-400 disabled:opacity-50 cursor-pointer transition-colors"
                >
                  Leave game
                </button>
              </div>
            </>
          )}

          {error && (
            <div className="text-[#c87070] text-[10px] text-center">{error}</div>
          )}
        </div>
      </div>
    </div>
  )
}
