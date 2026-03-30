// frontend/src/components/ClockWidget.tsx
import type { ClockDto } from '../services/api'

interface ClockWidgetProps {
  clock: ClockDto
  isGm: boolean
  onIncrement: () => void
  onDecrement: () => void
  onEdit: () => void
  onDelete: () => void
}

const GAP_DEG = 3
const CX = 50
const CY = 50
const R_OUTER = 46
const R_INNER = 26

function segmentPath(startDeg: number, endDeg: number): string {
  const toRad = (d: number) => (d * Math.PI) / 180
  const x1o = CX + R_OUTER * Math.cos(toRad(startDeg))
  const y1o = CY + R_OUTER * Math.sin(toRad(startDeg))
  const x2o = CX + R_OUTER * Math.cos(toRad(endDeg))
  const y2o = CY + R_OUTER * Math.sin(toRad(endDeg))
  const x2i = CX + R_INNER * Math.cos(toRad(endDeg))
  const y2i = CY + R_INNER * Math.sin(toRad(endDeg))
  const x1i = CX + R_INNER * Math.cos(toRad(startDeg))
  const y1i = CY + R_INNER * Math.sin(toRad(startDeg))
  const largeArc = endDeg - startDeg > 180 ? 1 : 0
  return (
    `M ${x1o} ${y1o} ` +
    `A ${R_OUTER} ${R_OUTER} 0 ${largeArc} 1 ${x2o} ${y2o} ` +
    `L ${x2i} ${y2i} ` +
    `A ${R_INNER} ${R_INNER} 0 ${largeArc} 0 ${x1i} ${y1i} Z`
  )
}

export function ClockWidget({
  clock, isGm, onIncrement, onDecrement, onEdit, onDelete,
}: ClockWidgetProps) {
  const { segmentCount, currentValue, name } = clock
  const degPerSeg = 360 / segmentCount

  return (
    <div className="flex flex-col items-center gap-1.5">
      <svg viewBox="0 0 100 100" className="w-20 h-20">
        {Array.from({ length: segmentCount }, (_, i) => {
          const startDeg = -90 + degPerSeg * i + GAP_DEG
          const endDeg = -90 + degPerSeg * (i + 1) - GAP_DEG
          const filled = i < currentValue
          return (
            <path
              key={i}
              d={segmentPath(startDeg, endDeg)}
              fill={filled ? '#c8a96e' : '#1a1a24'}
              stroke="#2a2a35"
              strokeWidth="1"
            />
          )
        })}
      </svg>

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
