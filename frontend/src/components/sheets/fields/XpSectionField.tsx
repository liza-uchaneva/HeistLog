import { useSheet } from '../../../context/SheetContext'
import type { SchemaField, XpPrompt } from '../../../services/sheets'
import { FieldLabel } from './FieldLabel'

export function XpSectionField({ field, path }: { field: SchemaField; path: string }) {
  const { values, updateField, canEdit } = useSheet()
  const max = field.track?.max ?? 0
  const trackPath = `${path}.track`
  const filled = (values.get(trackPath) as number) ?? 0
  const click = (i: number) => {
    if (!canEdit) return
    const next = i + 1 === filled ? i : i + 1
    updateField(trackPath, next === 0 ? null : next)
  }

  return (
    <div className="mb-2">
      <FieldLabel text={field.label} />
      <div className="flex gap-1 mb-3 flex-wrap">
        {Array.from({ length: max }, (_, i) => (
          <span key={i} onClick={() => click(i)}
            className={`w-[15px] h-[18px] rounded-[2px] border inline-block ${canEdit ? 'cursor-pointer' : ''} ${
              i < filled ? 'bg-hl-gold border-hl-gold' : 'border-hl-border-mid'
            }`} />
        ))}
      </div>
      <div className="flex flex-col gap-1.5">
        {(field.prompts ?? []).map((p, i) => <Prompt key={i} prompt={p} path={path} />)}
      </div>
    </div>
  )

  function Prompt({ prompt, path }: { prompt: XpPrompt; path: string }) {
    if (!prompt.blankId) {
      return <div className="text-hl-text-3 text-[11.5px] leading-relaxed pl-3.5 relative before:content-['▸'] before:absolute before:left-0 before:text-hl-muted">{prompt.text}</div>
    }
    const bp = `${path}.${prompt.blankId}`
    const parts = prompt.text.split(`{${prompt.blankId}}`)
    return (
      <div className="text-hl-text-3 text-[11.5px] leading-relaxed pl-3.5 relative before:content-['▸'] before:absolute before:left-0 before:text-hl-muted">
        {parts[0]}
        <input
          value={(values.get(bp) as string) ?? ''}
          disabled={!canEdit}
          onChange={e => updateField(bp, e.target.value || null)}
          className="inline-block bg-transparent border-b border-hl-gold text-hl-gold text-[11.5px] px-1 outline-none w-24 disabled:opacity-60"
        />
        {parts[1]}
      </div>
    )
  }
}
