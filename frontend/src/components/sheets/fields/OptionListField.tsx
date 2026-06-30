import { useSheet } from '../../../context/SheetContext'
import type { SchemaField } from '../../../services/sheets'
import { FieldLabel } from './FieldLabel'

export function OptionListField({ field, path }: { field: SchemaField; path: string }) {
  const { values, updateField, canEdit } = useSheet()
  const choices = field.choices ?? []

  return (
    <div className="mb-2">
      <FieldLabel text={field.label} />
      <div className="flex flex-col gap-2.5">
        {choices.map(c => {
          const p = `${path}.${c.id}`
          const v = values.get(p)
          const count = c.count ?? 0
          const filled = (v as number) ?? 0
          const on = v === true

          const toggleBool = () => canEdit && updateField(p, on ? null : true)
          const clickBox = (i: number) => {
            if (!canEdit) return
            const next = i + 1 === filled ? i : i + 1
            updateField(p, next === 0 ? null : next)
          }

          return (
            <div key={c.id} className="flex items-start gap-2.5">
              {count > 0 ? (
                <div className="flex gap-1 mt-0.5 shrink-0">
                  {Array.from({ length: count }, (_, i) => (
                    <span key={i} onClick={() => clickBox(i)}
                      className={`w-[15px] h-[15px] rounded-[3px] border inline-block ${canEdit ? 'cursor-pointer' : ''} ${
                        i < filled ? 'bg-hl-gold border-hl-gold' : 'border-hl-border-mid'
                      }`} />
                  ))}
                </div>
              ) : (
                <span onClick={toggleBool}
                  className={`w-[15px] h-[15px] rounded-[3px] border inline-block mt-0.5 shrink-0 ${canEdit ? 'cursor-pointer' : ''} ${
                    on ? 'bg-hl-gold border-hl-gold' : 'border-hl-border-mid'
                  }`} />
              )}
              <div>
                <div className="text-hl-text text-[12.5px] font-semibold">{c.label}</div>
                {c.description && <div className="text-hl-subtle text-[11.5px] leading-relaxed mt-0.5">{c.description}</div>}
              </div>
            </div>
          )
        })}
      </div>
    </div>
  )
}
