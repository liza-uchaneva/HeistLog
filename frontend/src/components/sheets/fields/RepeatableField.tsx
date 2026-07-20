import { useSheet } from '../../../context/SheetContext'
import type { SchemaField } from '../../../services/sheets'
import { FieldLabel } from './FieldLabel'
import { FieldView } from '../SheetSection'
import { LabelField } from './LabelField'

function escapeRegex(s: string) { return s.replace(/[.*+?^${}()|[\]\\]/g, '\\$&') }

// Field types simple enough to sit side-by-side in a single horizontal row.
const INLINE_TYPES = new Set(['checkbox', 'label', 'text', 'number'])

export function RepeatableField({ field, path }: { field: SchemaField; path: string }) {
  const { values, updateField, canEdit } = useSheet()
  const itemFields = field.itemFields ?? []
  // A row lays out horizontally when it holds only inline fields; anything
  // richer (badge-set, radio, …) renders as a stacked block.
  const compact = itemFields.length > 0 && itemFields.every(f => INLINE_TYPES.has(f.type))
  const dynamic = field.count == null

  let indices: number[]
  if (dynamic) {
    const re = new RegExp(`^${escapeRegex(path)}\\[(\\d+)\\]\\.`)
    const set = new Set<number>()
    for (const k of values.keys()) { const m = k.match(re); if (m) set.add(Number(m[1])) }
    indices = [...set].sort((a, b) => a - b)
  } else {
    indices = Array.from({ length: field.count ?? 0 }, (_, i) => i)
  }

  const add = () => {
    const next = indices.length ? Math.max(...indices) + 1 : 0
    // seed the first sub-field with an empty value so the row materializes
    const first = itemFields[0]
    if (first) updateField(`${path}[${next}].${first.id}`, first.type === 'checkbox' ? null : '')
  }

  const removeItem = (i: number) => {
    const re = new RegExp(`^${escapeRegex(path)}\\[${i}\\]\\.`)
    for (const k of [...values.keys()]) if (re.test(k)) updateField(k, null)
  }

  return (
    <div className="mb-2">
      <FieldLabel text={field.label} />
      <div className="flex flex-col gap-2">
        {indices.map(i => (
          <div key={i} className={compact
            ? 'flex items-center gap-2 border-b border-hl-border pb-1'
            : 'border border-hl-border rounded p-2.5'}>
            {!compact && (
              <div className="flex items-center justify-between mb-1.5">
                <span className="text-hl-muted text-[9px] tracking-[1px] uppercase">{(field.label ?? 'Item')} {i + 1}</span>
                {dynamic && canEdit && (
                  <button onClick={() => removeItem(i)} className="text-hl-muted hover:text-hl-red text-[11px] cursor-pointer">✕</button>
                )}
              </div>
            )}
            <div className={compact ? 'flex items-center gap-2 flex-1' : 'flex flex-col gap-1'}>
              {itemFields.map(sub => {
                // A `label` is static text from the template's `items`, not a stored value.
                if (sub.type === 'label')
                  return <LabelField key={sub.id} text={String(field.items?.[i]?.[sub.id] ?? '')} />
                const grow = compact && (sub.type === 'text' || sub.type === 'number')
                return (
                  <div key={sub.id} className={grow ? 'flex-1' : undefined}>
                    <FieldView field={sub} path={`${path}[${i}].${sub.id}`} />
                  </div>
                )
              })}
            </div>
            {compact && dynamic && canEdit && (
              <button onClick={() => removeItem(i)} className="text-hl-muted hover:text-hl-red text-[11px] cursor-pointer">✕</button>
            )}
          </div>
        ))}
      </div>
      {dynamic && canEdit && (
        <button onClick={add}
          className="mt-2 text-hl-gold text-[11px] border border-dashed border-hl-border-mid rounded px-2.5 py-1 cursor-pointer">
          + Add
        </button>
      )}
    </div>
  )
}
