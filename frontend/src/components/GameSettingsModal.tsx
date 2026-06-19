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
        ? 'bg-hl-gold-bg text-hl-gold border-hl-gold-border'
        : 'bg-hl-surface text-hl-subtle border-hl-border'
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
        className="bg-hl-surface border border-hl-border rounded-lg w-full max-w-sm mx-4"
        onClick={e => e.stopPropagation()}
      >
        {/* Header */}
        <div className="flex items-center justify-between px-4 py-3 border-b border-hl-border">
          <span className="text-hl-text text-[13px] font-medium">Game Settings</span>
          <button
            onClick={onClose}
            className="text-hl-muted hover:text-hl-text text-[16px] leading-none cursor-pointer transition-colors"
          >
            ✕
          </button>
        </div>

        <div className="flex flex-col p-4 gap-4">
          {isGm ? (
            <>
              {/* Edit game */}
              <div>
                <div className="text-hl-muted text-[9px] tracking-[1px] uppercase mb-2">Edit game</div>
                <div className="flex flex-col gap-2">
                  <input
                    value={editName}
                    onChange={e => setEditName(e.target.value)}
                    maxLength={200}
                    placeholder="Game name"
                    className="bg-hl-inset border border-hl-border rounded text-hl-text text-[12px] px-2 py-1.5 outline-none focus:border-hl-border-mid"
                  />
                  <textarea
                    value={editDescription}
                    onChange={e => setEditDescription(e.target.value)}
                    placeholder="Description (optional)"
                    rows={5}
                    className="bg-hl-inset border border-hl-border rounded text-hl-text text-[12px] px-2 py-1.5 outline-none focus:border-hl-border-mid resize-none"
                  />
                  <button
                    onClick={handleSave}
                    disabled={saving || !editName.trim()}
                    className="self-end bg-hl-gold-bg border border-hl-gold-border text-hl-gold text-[11px] px-3 py-1 rounded hover:bg-hl-gold-border disabled:opacity-50 cursor-pointer"
                  >
                    {saving ? 'Saving…' : 'Save'}
                  </button>
                </div>
              </div>

              {/* Players */}
              <div>
                <div className="text-hl-muted text-[9px] tracking-[1px] uppercase mb-2">Players</div>
                <div className="flex flex-col gap-1.5">
                  {game.participants.map(p => (
                    <div key={p.userId} className="flex items-center justify-between gap-2">
                      <span className="text-hl-text text-[11px] truncate">{p.displayName}</span>
                      <div className="flex items-center gap-1.5 shrink-0">
                        <RoleBadge role={p.role} />
                        {p.userId !== currentUserId && (
                          <button
                            onClick={() => handleRemovePlayer(p.userId, p.displayName)}
                            disabled={working}
                            className="text-hl-border-mid hover:text-hl-red text-[12px] leading-none disabled:opacity-50 cursor-pointer transition-colors"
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
              <div className="border-t border-hl-border pt-3">
                <button
                  onClick={handleDeleteGame}
                  disabled={working}
                  className="text-hl-red text-[11px] hover:text-red-400 disabled:opacity-50 cursor-pointer transition-colors"
                >
                  Delete game
                </button>
              </div>
            </>
          ) : (
            <>
              {/* Players — read only */}
              <div>
                <div className="text-hl-muted text-[9px] tracking-[1px] uppercase mb-2">Players</div>
                <div className="flex flex-col gap-1.5">
                  {game.participants.map(p => (
                    <div key={p.userId} className="flex items-center justify-between gap-2">
                      <span className="text-hl-text text-[11px] truncate">{p.displayName}</span>
                      <RoleBadge role={p.role} />
                    </div>
                  ))}
                </div>
              </div>

              {/* Leave game */}
              <div className="border-t border-hl-border pt-3">
                <button
                  onClick={handleLeaveGame}
                  disabled={working}
                  className="text-hl-red text-[11px] hover:text-red-400 disabled:opacity-50 cursor-pointer transition-colors"
                >
                  Leave game
                </button>
              </div>
            </>
          )}

          {error && (
            <div className="text-hl-red text-[10px] text-center">{error}</div>
          )}
        </div>
      </div>
    </div>
  )
}
