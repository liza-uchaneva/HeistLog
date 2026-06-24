// frontend/src/components/ClockWidget.tsx
import type { ClockDto } from '../services/api'
import { ClockFace } from './ClockFace'

interface ClockWidgetProps {
  clock: ClockDto
  isGm: boolean
  onIncrement: () => void
  onDecrement: () => void
  onEdit: () => void
  onDelete: () => void
}


export function ClockWidget({
  clock, isGm, onIncrement, onDecrement, onEdit, onDelete,
}: ClockWidgetProps) {
  const { segmentCount, currentValue, name, isTemporary, isVisibleToPlayers } = clock
  const color = isTemporary ? 'var(--hl-blue)' : 'var(--hl-gold)'
  const hidden = isGm && !isVisibleToPlayers

  return (
    <div className={`flex flex-col items-center gap-1.5 rounded p-1 ${hidden ? 'opacity-60 border border-dashed border-hl-entity-hidden' : ''}`}>
      <ClockFace segmentCount={segmentCount} currentValue={currentValue} size={80} color={color} />

      <div className="text-hl-text text-[11px] text-center leading-tight max-w-[80px] truncate">
        {name}
      </div>

      {isGm && (
        <div className="flex items-center gap-1.5">
          <button
            onClick={onDecrement}
            className="w-5 h-5 flex items-center justify-center bg-hl-surface border border-hl-border rounded text-hl-text-2 text-xs hover:text-hl-text hover:border-hl-border-mid transition-colors cursor-pointer"
          >
            −
          </button>
          <button
            onClick={onIncrement}
            className="w-5 h-5 flex items-center justify-center bg-hl-surface border border-hl-border rounded text-hl-text-2 text-xs hover:text-hl-text hover:border-hl-border-mid transition-colors cursor-pointer"
          >
            +
          </button>
          <button
            onClick={onEdit}
            className="text-hl-muted text-[10px] hover:text-hl-text-2 transition-colors cursor-pointer"
          >
            Edit
          </button>
          <button
            onClick={onDelete}
            className="text-hl-muted text-[10px] hover:text-red-400 transition-colors cursor-pointer"
          >
            Delete
          </button>
        </div>
      )}
    </div>
  )
}
