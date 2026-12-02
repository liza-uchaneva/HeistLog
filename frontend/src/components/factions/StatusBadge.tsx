// frontend/src/components/factions/StatusBadge.tsx
import { formatStatus, statusStyle } from './status'

export function StatusBadge({ value, className = '' }: { value: number; className?: string }) {
  return (
    <span
      className={`inline-block border rounded px-1.5 py-px text-[9px] whitespace-nowrap ${className}`}
      style={statusStyle(value)}
    >
      {formatStatus(value)}
    </span>
  )
}
