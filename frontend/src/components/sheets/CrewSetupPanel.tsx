import { useRef, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { sheetsApi, type SheetSchema } from '../../services/sheets'

interface CrewSetupPanelProps {
  onDraftReady: (yaml: string, schema: SheetSchema) => void
}

export function CrewSetupPanel({ onDraftReady }: CrewSetupPanelProps) {
  const fileRef = useRef<HTMLInputElement>(null)
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  const { data: bundled = [] } = useQuery({
    queryKey: ['bundled-templates'],
    queryFn: () => sheetsApi.listBundled(),
  })

  async function handleDownload(fileName: string) {
    const text = await sheetsApi.downloadBundledText(fileName)
    const blob = new Blob([text], { type: 'text/yaml' })
    const url = URL.createObjectURL(blob)
    const a = document.createElement('a')
    a.href = url
    a.download = fileName
    a.click()
    URL.revokeObjectURL(url)
  }

  async function handleFile(e: React.ChangeEvent<HTMLInputElement>) {
    const file = e.target.files?.[0]
    e.target.value = '' // allow re-selecting the same file
    if (!file) return
    setError(null)
    setBusy(true)
    try {
      const yaml = await file.text()
      const schema = await sheetsApi.previewTemplate(yaml)
      onDraftReady(yaml, schema)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Could not read that YAML file.')
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="flex flex-col gap-3 rounded border border-hl-border bg-hl-surface p-4">
      <div className="text-[12px] font-semibold text-hl-text">Set up the crew sheet</div>
      <p className="text-[11px] text-hl-muted">
        Download a starter template, edit it, then upload your YAML. You&apos;ll review it before it goes live.
      </p>

      <div className="flex flex-col gap-1">
        {bundled.map(b => (
          <button
            key={b.fileName}
            onClick={() => handleDownload(b.fileName)}
            className="self-start rounded-full px-3 py-1 text-[10px] text-hl-gold hover:text-hl-gold-light transition-colors cursor-pointer"
          >
            ↓ Download “{b.name}” starter
          </button>
        ))}
      </div>

      <div>
        <button
          onClick={() => fileRef.current?.click()}
          disabled={busy}
          className="rounded-full border border-hl-gold-border bg-hl-gold-bg px-3 py-1 text-[10px] text-hl-gold transition-colors cursor-pointer disabled:opacity-50"
        >
          {busy ? 'Reading…' : 'Upload YAML'}
        </button>
        <input ref={fileRef} type="file" accept=".yaml,.yml" className="hidden" onChange={handleFile} />
      </div>

      {error && (
        <pre className="whitespace-pre-wrap rounded border border-hl-border bg-hl-inset p-2 text-[10px] text-hl-subtle">
          {error}
        </pre>
      )}
    </div>
  )
}
