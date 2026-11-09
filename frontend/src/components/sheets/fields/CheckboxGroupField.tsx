import { useField } from '../../../context/SheetContext'
import type { SchemaField } from '../../../services/sheets'
import { FieldLabel } from './FieldLabel'

export function CheckboxGroupField({ field, path }: { field: SchemaField; path: string }) {
  const { value, setValue, canEdit } = useField(path)
  const count = field.count ?? 1
  const filled = (value as number) ?? 0
  const click = (i: number) => {
    if (!canEdit) return
    const next = i + 1 === filled ? i : i + 1
    setValue(next === 0 ? null : next)
  }
  // `groups` splits the boxes into spaced sub-groups (tight within, gap between);
  // without it the whole count is one group. Sizes are validated to sum to count.
  const sizes = field.groups?.length ? field.groups : [count]
  let start = 0
  const chunks = sizes.map(size => {
    const chunk = Array.from({ length: size }, (_, k) => start + k)
    start += size
    return chunk
  })
  return (
    <div className="mb-3">
      <FieldLabel text={field.label} />
      <div className="flex gap-4 flex-wrap">
        {chunks.map((chunk, ci) => (
          <div key={ci} className="flex gap-1">
            {chunk.map(i => (
              <span key={i} onClick={() => click(i)}
                className={`w-[15px] h-[15px] rounded-[3px] border inline-block ${canEdit ? 'cursor-pointer' : ''} ${
                  i < filled ? 'bg-hl-gold border-hl-gold' : 'border-hl-border-mid'
                }`} />
            ))}
          </div>
        ))}
      </div>
    </div>
  )
}
