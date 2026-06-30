import { useField } from '../../../context/SheetContext'
import type { SchemaField } from '../../../services/sheets'
import { FieldLabel } from './FieldLabel'

export function NumberField({ field, path }: { field: SchemaField; path: string }) {
  const { value, setValue, canEdit } = useField(path)
  const n = (value as number) ?? 0
  const min = field.min ?? 0
  const max = field.max ?? 999
  const set = (v: number) => setValue(Math.max(min, Math.min(max, v)))

  return (
    <div className="mb-2">
      <FieldLabel text={field.label} />
      <div className="inline-flex items-center gap-2">
        <button disabled={!canEdit} onClick={() => set(n - 1)}
          className="text-hl-muted text-sm disabled:opacity-40 cursor-pointer">−</button>
        <span className="w-8 text-center text-hl-text text-[14px]">{n}</span>
        <button disabled={!canEdit} onClick={() => set(n + 1)}
          className="text-hl-muted text-sm disabled:opacity-40 cursor-pointer">+</button>
      </div>
    </div>
  )
}
