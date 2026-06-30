import { useSheet } from '../../../context/SheetContext'
import type { SchemaField } from '../../../services/sheets'

const FILL: Record<string, string> = {
  gold: 'bg-hl-gold border-hl-gold',
  blue: 'bg-hl-blue border-hl-blue',
  red: 'bg-hl-red border-hl-red',
}
const TEXT: Record<string, string> = {
  gold: 'text-hl-gold', blue: 'text-hl-blue', red: 'text-hl-red',
}

export function DualTrackField({ field, path }: { field: SchemaField; path: string }) {
  const { values, updateField, canEdit } = useSheet()
  const max = field.max ?? 0
  const left = field.left!
  const right = field.right!
  const leftMax = max
  const rightMax = right.max ?? max

  const lp = `${path}.${left.id}`
  const rp = `${path}.${right.id}`
  const L = (values.get(lp) as number) ?? 0
  const R = (values.get(rp) as number) ?? 0

  const setL = (v: number) => {
    const clamped = Math.max(0, Math.min(Math.min(leftMax, max - R), v))
    updateField(lp, clamped === 0 ? null : clamped)
  }
  const setR = (v: number) => {
    const clamped = Math.max(0, Math.min(Math.min(rightMax, max - L), v))
    updateField(rp, clamped === 0 ? null : clamped)
  }

  const fillL = FILL[left.color] ?? FILL.gold
  const fillR = FILL[right.color] ?? FILL.blue

  return (
    <div className="mb-3 inline-block">
      <div className="flex justify-between mb-1.5">
        <span className={`text-[10px] tracking-[2px] uppercase ${TEXT[left.color] ?? TEXT.gold}`}>{left.label}</span>
        <span className={`text-[10px] tracking-[2px] uppercase ${TEXT[right.color] ?? TEXT.blue}`}>{right.label}</span>
      </div>
      <div className="flex gap-1">
        {Array.from({ length: max }, (_, i) => {
          const isL = i < L
          const isR = i >= max - R
          return <span key={i} className={`w-4 h-4 rounded-[3px] border inline-block ${
            isL ? fillL : isR ? fillR : 'border-hl-border-mid'
          }`} />
        })}
      </div>
      {canEdit && (
        <div className="flex justify-between mt-1.5 text-[11px] text-hl-muted">
          <span className="flex items-center gap-1">
            <button onClick={() => setL(L - 1)} className="cursor-pointer">−</button>
            <span className="w-4 text-center text-hl-text-2">{L}</span>
            <button onClick={() => setL(L + 1)} className="cursor-pointer">+</button>
          </span>
          <span className="flex items-center gap-1">
            <button onClick={() => setR(R - 1)} className="cursor-pointer">−</button>
            <span className="w-4 text-center text-hl-text-2">{R}</span>
            <button onClick={() => setR(R + 1)} className="cursor-pointer">+</button>
          </span>
        </div>
      )}
    </div>
  )
}
