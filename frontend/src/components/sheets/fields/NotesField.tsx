import { useSheet } from '../../../context/SheetContext'
import type { SchemaField } from '../../../services/sheets'
import { FieldLabel } from './FieldLabel'

export function NotesField({ field, path }: { field: SchemaField; path: string }) {
  const { values, updateField, canEdit } = useSheet()
  const prefix = `${path}.`
  const entries = [...values.keys()]
    .filter(k => k.startsWith(prefix) && !k.slice(prefix.length).includes('.'))
    .map(k => ({ key: k, text: (values.get(k) as string) ?? '' }))

  const add = () => updateField(`${path}.${crypto.randomUUID()}`, '')

  return (
    <div className="mb-2">
      <FieldLabel text={field.label} />
      <div className="flex flex-col gap-1.5">
        {entries.map(e => (
          <div key={e.key} className="flex items-start gap-2 bg-hl-inset border border-hl-border rounded px-2 py-1.5">
            <textarea
              value={e.text}
              disabled={!canEdit}
              onChange={ev => updateField(e.key, ev.target.value)}
              rows={2}
              className="flex-1 bg-transparent text-hl-text text-[12px] outline-none resize-none disabled:opacity-60"
            />
            {canEdit && (
              <button onClick={() => updateField(e.key, null)}
                className="text-hl-muted hover:text-hl-red text-[11px] cursor-pointer">✕</button>
            )}
          </div>
        ))}
      </div>
      {canEdit && (
        <button onClick={add}
          className="mt-2 text-hl-gold text-[11px] border border-dashed border-hl-border-mid rounded px-2.5 py-1 cursor-pointer">
          {field.addLabel ?? '+ Add note'}
        </button>
      )}
    </div>
  )
}
