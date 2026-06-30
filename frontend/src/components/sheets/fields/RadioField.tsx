import { useField } from '../../../context/SheetContext'
import type { SchemaField } from '../../../services/sheets'
import { FieldLabel } from './FieldLabel'

export function RadioField({ field, path }: { field: SchemaField; path: string }) {
  const { value, setValue, canEdit } = useField(path)
  const options = field.options ?? []
  return (
    <div className="mb-2">
      <FieldLabel text={field.label} />
      <div className="flex flex-wrap gap-3">
        {options.map(opt => {
          const selected = value === opt
          return (
            <span key={opt} onClick={() => canEdit && setValue(opt)}
              className={`inline-flex items-center gap-1.5 text-[12px] ${canEdit ? 'cursor-pointer' : ''} ${
                selected ? 'text-hl-text' : 'text-hl-text-3'
              }`}>
              <span className={`w-[13px] h-[13px] rounded-full border inline-block ${
                selected ? 'border-hl-gold' : 'border-hl-muted'
              }`} style={selected ? { boxShadow: 'inset 0 0 0 3px var(--hl-gold)' } : undefined} />
              {opt}
            </span>
          )
        })}
      </div>
    </div>
  )
}
