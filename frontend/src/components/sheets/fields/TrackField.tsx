import { useField } from '../../../context/SheetContext'
import type { SchemaField } from '../../../services/sheets'
import { FieldLabel } from './FieldLabel'

export function TrackField({ field, path }: { field: SchemaField; path: string }) {
  const { value, setValue, canEdit } = useField(path)
  const max = field.max ?? 0
  const filled = (value as number) ?? 0
  const click = (i: number) => {
    if (!canEdit) return
    const next = i + 1 === filled ? i : i + 1
    setValue(next === 0 ? null : next)
  }
  return (
    <div className="mb-2">
      <FieldLabel text={field.label} />
      <div className="flex gap-1 flex-wrap">
        {Array.from({ length: max }, (_, i) => (
          <span key={i} onClick={() => click(i)}
            className={`w-4 h-4 rounded-[3px] border inline-block ${canEdit ? 'cursor-pointer' : ''} ${
              i < filled ? 'bg-hl-gold border-hl-gold' : 'border-hl-border-mid'
            }`} />
        ))}
      </div>
    </div>
  )
}
