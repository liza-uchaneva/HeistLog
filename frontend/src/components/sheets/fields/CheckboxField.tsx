import { useField } from '../../../context/SheetContext'
import type { SchemaField } from '../../../services/sheets'

export function CheckboxField({ field, path }: { field: SchemaField; path: string }) {
  const { value, setValue, canEdit } = useField(path)
  const on = value === true
  return (
    <label className={`flex items-center gap-2 mb-1.5 text-hl-text text-[12px] ${canEdit ? 'cursor-pointer' : ''}`}>
      <span
        onClick={() => canEdit && setValue(on ? null : true)}
        className={`w-[15px] h-[15px] rounded-[3px] border inline-block shrink-0 ${
          on ? 'bg-hl-gold border-hl-gold' : 'border-hl-border-mid'
        }`}
      />
      {field.label}
    </label>
  )
}
