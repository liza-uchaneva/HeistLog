import { useField } from '../../../context/SheetContext'
import type { SchemaField } from '../../../services/sheets'
import { ClockFace } from '../../ClockFace'
import { fieldColorVar } from './fieldColor'

const BTN =
  'w-5 h-5 flex items-center justify-center bg-hl-surface border border-hl-border rounded text-hl-text-2 text-xs hover:text-hl-text hover:border-hl-border-mid transition-colors cursor-pointer'

/** A segmented clock like the Game page's, with the label underneath; −/+ only when editable. */
export function ClockField({ field, path }: { field: SchemaField; path: string }) {
  const { value, setValue, canEdit } = useField(path)
  const segments = field.segments ?? 4
  const filled = (value as number) ?? 0
  const set = (n: number) => {
    const next = Math.max(0, Math.min(segments, n))
    setValue(next === 0 ? null : next)
  }

  return (
    <div className="mb-2 flex flex-col items-center gap-1.5">
      <ClockFace segmentCount={segments} currentValue={filled} size={56} color={fieldColorVar(field.color)} />
      {field.label && (
        <div className="text-center text-[10px] uppercase tracking-[1px] text-hl-text-2">{field.label}</div>
      )}
      {canEdit && (
        <div className="flex items-center gap-1.5">
          <button type="button" aria-label="Decrease" onClick={() => set(filled - 1)} className={BTN}>−</button>
          <button type="button" aria-label="Increase" onClick={() => set(filled + 1)} className={BTN}>+</button>
        </div>
      )}
    </div>
  )
}
