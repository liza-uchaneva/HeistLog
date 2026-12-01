import { useRef, useState } from 'react'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { sheetsApi, type PlaybookDto } from '../../services/sheets'

export function PlaybookManager({ gameId }: { gameId: string }) {
  const queryClient = useQueryClient()
  const fileRef = useRef<HTMLInputElement>(null)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const { data: playbooks = [] } = useQuery({
    queryKey: ['playbooks', gameId],
    queryFn: () => sheetsApi.listPlaybooks(gameId),
  })

  async function handleFile(e: React.ChangeEvent<HTMLInputElement>) {
    const file = e.target.files?.[0]
    e.target.value = ''
    if (!file) return
    setError(null)
    setBusy(true)
    try {
      const yaml = await file.text()
      const template = await sheetsApi.uploadTemplate(yaml)
      await sheetsApi.addPlaybook(gameId, template.id)
      queryClient.invalidateQueries({ queryKey: ['playbooks', gameId] })
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Could not add that playbook.')
    } finally {
      setBusy(false)
    }
  }

  async function handleRemove(pb: PlaybookDto) {
    await sheetsApi.removePlaybook(gameId, pb.id)
    queryClient.invalidateQueries({ queryKey: ['playbooks', gameId] })
  }

  return (
    <div className="flex flex-col gap-2 rounded border border-hl-border bg-hl-surface p-4">
      <div className="text-[12px] font-semibold text-hl-text">Playbooks</div>
      <p className="text-[11px] text-hl-muted">
        Upload character playbooks (YAML with <code>sheet_type: character</code>). Players pick one to make their character.
      </p>

      <div className="flex flex-col gap-1">
        {playbooks.map(pb => (
          <div key={pb.id} className="flex items-center justify-between text-[11px] text-hl-text-2">
            <span>{pb.name}</span>
            <button
              onClick={() => handleRemove(pb)}
              className="rounded-full px-2 py-0.5 text-[10px] text-hl-muted hover:text-hl-red transition-colors cursor-pointer"
            >
              remove
            </button>
          </div>
        ))}
        {playbooks.length === 0 && <div className="text-[10px] text-hl-subtle">No playbooks yet.</div>}
      </div>

      <div>
        <button
          onClick={() => fileRef.current?.click()}
          disabled={busy}
          className="rounded-full border border-hl-gold-border bg-hl-gold-bg px-3 py-1 text-[10px] text-hl-gold transition-colors cursor-pointer disabled:opacity-50"
        >
          {busy ? 'Adding…' : '+ Add playbook'}
        </button>
        <input ref={fileRef} type="file" accept=".yaml,.yml" className="hidden" onChange={handleFile} />
      </div>

      {error && (
        <pre className="whitespace-pre-wrap rounded border border-hl-border bg-hl-inset p-2 text-[10px] text-hl-subtle">{error}</pre>
      )}
    </div>
  )
}
