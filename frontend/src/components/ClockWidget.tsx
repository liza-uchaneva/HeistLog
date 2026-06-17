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
  const { segmentCount, currentValue, name, isTemporary } = clock
  const color = isTemporary ? '#6e9ec8' : '#c8a96e'

  return (
    <div className="flex flex-col items-center gap-1.5">
      <ClockFace segmentCount={segmentCount} currentValue={currentValue} size={80} color={color} />

      <div className="text-[#e8e8f0] text-[11px] text-center leading-tight max-w-[80px] truncate">
        {name}
      </div>

      {isGm && (
        <div className="flex items-center gap-1.5">
          <button
            onClick={onDecrement}
            className="w-5 h-5 flex items-center justify-center bg-[#1a1a24] border border-[#2a2a35] rounded text-[#a0a0b8] text-xs hover:text-[#e8e8f0] hover:border-[#3a3a4a] transition-colors cursor-pointer"
          >
            −
          </button>
          <button
            onClick={onIncrement}
            className="w-5 h-5 flex items-center justify-center bg-[#1a1a24] border border-[#2a2a35] rounded text-[#a0a0b8] text-xs hover:text-[#e8e8f0] hover:border-[#3a3a4a] transition-colors cursor-pointer"
          >
            +
          </button>
          <button
            onClick={onEdit}
            className="text-[#6b6b7a] text-[10px] hover:text-[#a0a0b8] transition-colors cursor-pointer"
          >
            Edit
          </button>
          <button
            onClick={onDelete}
            className="text-[#6b6b7a] text-[10px] hover:text-red-400 transition-colors cursor-pointer"
          >
            Delete
          </button>
        </div>
      )}
    </div>
  )
}
