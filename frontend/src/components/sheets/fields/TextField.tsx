import { useField } from '../../../context/SheetContext'
import type { SchemaField } from '../../../services/sheets'
import { FieldLabel } from './FieldLabel'

export function TextField({ field, path }: { field: SchemaField; path: string }) {
  const { value, setValue, canEdit } = useField(path)
  return (
    <div className="mb-2">
      <FieldLabel text={field.label} />
      <input
        type="text"
        value={(value as string) ?? ''}
        disabled={!canEdit}
        onChange={e => setValue(e.target.value || null)}
        className="w-full bg-hl-inset border-b border-hl-border-mid text-hl-text text-[13px] px-1 py-1 outline-none focus:border-hl-gold disabled:opacity-60"
      />
    </div>
  )
}
