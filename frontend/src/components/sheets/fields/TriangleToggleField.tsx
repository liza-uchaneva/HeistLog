import { useField } from '../../../context/SheetContext'
import type { SchemaField } from '../../../services/sheets'
import { fieldColorVar } from './fieldColor'

const UP = '7,1 13,11 1,11'
const DOWN = '1,1 13,1 7,11'

/** `▲▼ Label`: two independent triangle checkboxes side by side, saved at `{path}.up` / `{path}.down`. */
export function TriangleToggleField({ field, path }: { field: SchemaField; path: string }) {
  const color = fieldColorVar(field.color)
  return (
    <div className="mb-2 flex items-center gap-2">
      <div className="flex items-center gap-[3px]">
        <Triangle path={`${path}.up`} points={UP} color={color} title="Up" />
        <Triangle path={`${path}.down`} points={DOWN} color={color} title="Down" />
      </div>
      {field.label && <span className="text-[12px] text-hl-text-2">{field.label}</span>}
    </div>
  )
}

function Triangle({ path, points, color, title }: { path: string; points: string; color: string; title: string }) {
  const { value, setValue, canEdit } = useField(path)
  const on = value === true
  return (
    <svg
      width={14}
      height={12}
      viewBox="0 0 14 12"
      role="checkbox"
      aria-checked={on}
      aria-label={title}
      onClick={() => canEdit && setValue(on ? null : true)}
      className={canEdit ? 'cursor-pointer' : undefined}
    >
      <polygon
        points={points}
        fill={on ? color : 'var(--hl-inset)'}
        stroke={on ? color : 'var(--hl-border-mid)'}
        strokeWidth={1.5}
        strokeLinejoin="round"
      />
    </svg>
  )
}
