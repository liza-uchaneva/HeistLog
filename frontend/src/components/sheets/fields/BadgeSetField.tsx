import { useSheet } from '../../../context/SheetContext'
import type { SchemaField } from '../../../services/sheets'
import { FieldLabel } from './FieldLabel'

export function slug(s: string): string {
  return s.trim().toLowerCase().replace(/ /g, '_')
}

export function BadgeSetField({ field, path }: { field: SchemaField; path: string }) {
  const { values, updateField, canEdit } = useSheet()
  const badges = field.badges ?? []
  return (
    <div className="mb-2">
      <FieldLabel text={field.label} />
      <div className="flex flex-wrap gap-1.5">
        {badges.map(b => {
          const p = `${path}.${slug(b)}`
          const on = values.get(p) === true
          return (
            <span key={b} onClick={() => canEdit && updateField(p, on ? null : true)}
              className={`text-[8.5px] tracking-[1px] uppercase px-1.5 py-0.5 rounded border ${canEdit ? 'cursor-pointer' : ''} ${
                on ? 'bg-hl-red-bg border-hl-red-border text-hl-red' : 'border-hl-border text-hl-muted'
              }`}>
              {b}
            </span>
          )
        })}
      </div>
    </div>
  )
}
