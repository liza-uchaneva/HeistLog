// frontend/src/components/factions/StatusPicker.tsx
import { STATUS_LABELS, STATUS_VALUES, formatStatusNumber, statusStyle } from './status'

interface StatusPickerProps {
  value: number
  onChange: (value: number) => void
  disabled?: boolean
}

// Seven small buttons from −3 to +3; the current value is ringed.
export function StatusPicker({ value, onChange, disabled }: StatusPickerProps) {
  return (
    <div className="inline-flex gap-0.5" role="radiogroup">
      {STATUS_VALUES.map(v => (
        <button
          key={v}
          type="button"
          role="radio"
          aria-checked={v === value}
          title={STATUS_LABELS[v]}
          disabled={disabled}
          onClick={() => v !== value && onChange(v)}
          className={`w-6 h-5 border rounded text-[9px] cursor-pointer disabled:cursor-default ${
            v === value ? 'ring-1 ring-offset-1 ring-offset-hl-surface ring-hl-text-2' : 'opacity-60 hover:opacity-100'
          }`}
          style={statusStyle(v)}
        >
          {formatStatusNumber(v)}
        </button>
      ))}
    </div>
  )
}
