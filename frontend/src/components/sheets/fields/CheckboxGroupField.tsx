import { useField } from '../../../context/SheetContext'
import type { SchemaField } from '../../../services/sheets'

export function CheckboxGroupField({ field, path }: { field: SchemaField; path: string }) {
  const { value, setValue, canEdit } = useField(path)
  const count = field.count ?? 1
  const filled = (value as number) ?? 0
  const click = (i: number) => {
    if (!canEdit) return
    const next = i + 1 === filled ? i : i + 1
    setValue(next === 0 ? null : next)
  }
  return (
    <div className="flex items-center gap-2 mb-1.5 text-hl-text text-[12px]">
      <div className="flex gap-1">
        {Array.from({ length: count }, (_, i) => (
          <span key={i} onClick={() => click(i)}
            className={`w-[15px] h-[15px] rounded-[3px] border inline-block ${canEdit ? 'cursor-pointer' : ''} ${
              i < filled ? 'bg-hl-gold border-hl-gold' : 'border-hl-border-mid'
            }`} />
        ))}
      </div>
      {field.label}
    </div>
  )
}
