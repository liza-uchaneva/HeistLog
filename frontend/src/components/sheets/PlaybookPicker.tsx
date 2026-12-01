import { useState } from 'react'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { useNavigate } from 'react-router-dom'
import { sheetsApi } from '../../services/sheets'

export function PlaybookPicker({ gameId }: { gameId: string }) {
  const queryClient = useQueryClient()
  const navigate = useNavigate()
  const [selected, setSelected] = useState<string | null>(null)
  const [creating, setCreating] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const { data: playbooks = [] } = useQuery({
    queryKey: ['playbooks', gameId],
    queryFn: () => sheetsApi.listPlaybooks(gameId),
  })

  async function handleCreate() {
    if (!selected) return
    setCreating(true)
    setError(null)
    try {
      const sheet = await sheetsApi.createCharacter(gameId, selected)
      queryClient.invalidateQueries({ queryKey: ['sheets', gameId] })
      navigate(`/game/${gameId}/sheets/${sheet.id}`)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Could not create your character.')
      setCreating(false)
    }
  }

  if (playbooks.length === 0) {
    return <div className="p-4 text-xs text-hl-muted">The GM hasn&apos;t added any playbooks yet.</div>
  }

  return (
    <div className="flex flex-col gap-2 rounded border border-hl-border bg-hl-surface p-4">
      <div className="text-[12px] font-semibold text-hl-text">Create your character</div>
      <div className="flex flex-wrap gap-1">
        {playbooks.map(pb => (
          <button
            key={pb.id}
            onClick={() => setSelected(pb.templateId)}
            className={`rounded-full px-3 py-1 text-[10px] transition-colors cursor-pointer ${
              selected === pb.templateId
                ? 'bg-hl-gold-bg text-hl-gold border border-hl-gold-border'
                : 'text-hl-muted hover:text-hl-text-2 border border-hl-border'
            }`}
          >
            {pb.name}
          </button>
        ))}
      </div>
      <div>
        <button
          onClick={handleCreate}
          disabled={!selected || creating}
          className="rounded-full border border-hl-gold-border bg-hl-gold-bg px-3 py-1 text-[10px] text-hl-gold transition-colors cursor-pointer disabled:opacity-50"
        >
          {creating ? 'Creating…' : 'Create my character'}
        </button>
      </div>
      {error && <div className="text-[10px] text-hl-subtle">{error}</div>}
    </div>
  )
}
