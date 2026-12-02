// frontend/src/components/factions/FactionTemplateControl.tsx
// GM-only: the one YAML template every faction's sheet is built from.
import { useRef, useState } from 'react'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { sheetsApi } from '../../services/sheets'
import { factionKeys, factionsApi } from '../../services/factions'

export function FactionTemplateControl({ gameId }: { gameId: string }) {
  const queryClient = useQueryClient()
  const fileRef = useRef<HTMLInputElement>(null)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const { data: template } = useQuery({
    queryKey: factionKeys.template(gameId),
    queryFn: () => factionsApi.getTemplate(gameId),
  })

  async function handleFile(e: React.ChangeEvent<HTMLInputElement>) {
    const file = e.target.files?.[0]
    e.target.value = ''
    if (!file) return
    setBusy(true)
    setError(null)
    try {
      const yaml = await file.text()
      // Check first (preview saves nothing), so a wrong or invalid file gives a clear message
      // and doesn't end up in the template library.
      const schema = await sheetsApi.previewTemplate(yaml)
      if (schema.meta.sheetType !== 'faction') {
        setError(
          `This is a ${schema.meta.sheetType} template (sheet_type: ${schema.meta.sheetType}). ` +
          'The faction template needs sheet_type: faction.'
        )
        return
      }
      const uploaded = await sheetsApi.uploadTemplate(yaml)
      await factionsApi.setTemplate(gameId, uploaded.id)
      queryClient.invalidateQueries({ queryKey: factionKeys.template(gameId) })
      queryClient.invalidateQueries({ queryKey: factionKeys.detailRoot(gameId) })
    } catch (err) {
      setError(err instanceof Error ? `Couldn't use that template: ${err.message}` : "Couldn't use that template.")
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="flex flex-col gap-1 mb-2">
      <div className="flex items-center gap-1.5 text-[10px]">
        {template ? (
          <>
            <span className="text-hl-muted">Faction template:</span>
            <span className="text-hl-text-2">{template.name}</span>
            <span className="text-hl-border-mid">·</span>
            <button
              type="button"
              disabled={busy}
              onClick={() => fileRef.current?.click()}
              className="text-hl-gold hover:underline cursor-pointer disabled:opacity-50"
            >
              {busy ? 'Uploading…' : 'Replace'}
            </button>
          </>
        ) : (
          <button
            type="button"
            disabled={busy}
            onClick={() => fileRef.current?.click()}
            className="text-hl-gold hover:underline cursor-pointer disabled:opacity-50"
          >
            {busy ? 'Uploading…' : 'Upload faction template'}
          </button>
        )}
        <input ref={fileRef} type="file" accept=".yaml,.yml" className="hidden" onChange={handleFile} />
      </div>
      {error && <div className="text-hl-red text-[10px]">{error}</div>}
    </div>
  )
}
