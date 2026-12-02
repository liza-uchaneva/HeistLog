// frontend/src/components/LinkedClocksPanel.tsx
// The "Linked clocks" block shared by person/place cards and faction pages.
import { useState } from 'react'
import type { ClockDto, LinkedClockDto } from '../services/api'
import { ClockFace } from './ClockFace'

interface LinkedClocksPanelProps {
  linked: LinkedClockDto[]
  available: ClockDto[]
  isGm: boolean
  onLink: (clockId: string) => Promise<void>
  onUnlink: (clockId: string) => Promise<void>
}

export function LinkedClocksPanel({ linked, available, isGm, onLink, onUnlink }: LinkedClocksPanelProps) {
  const [showLinkPicker, setShowLinkPicker] = useState(false)
  const unlinkedClocks = available.filter(c => !linked.some(lc => lc.id === c.id))

  async function handleLink(clockId: string) {
    await onLink(clockId)
    setShowLinkPicker(false)
  }

  return (
    <div>
      <div className="text-hl-muted text-[9px] uppercase tracking-[1px] mb-1.5">Linked clocks</div>
      <div className="flex flex-wrap gap-1.5">
        {linked.map(lc => (
          <div key={lc.id} className="flex flex-col items-center gap-1 bg-hl-inset border border-hl-border rounded px-2 py-1.5">
            <ClockFace
              segmentCount={lc.segmentCount}
              currentValue={lc.currentValue}
              size={48}
              color={lc.isTemporary ? 'var(--hl-blue)' : 'var(--hl-gold)'}
            />
            <span className="text-hl-text-2 text-[9px]">{lc.name} {lc.currentValue}/{lc.segmentCount}</span>
            {isGm && (
              <button
                onClick={() => onUnlink(lc.id)}
                className="text-hl-border-mid hover:text-red-400 text-[9px] cursor-pointer"
              >
                ✕
              </button>
            )}
          </div>
        ))}
        {isGm && !showLinkPicker && unlinkedClocks.length > 0 && (
          <button
            onClick={() => setShowLinkPicker(true)}
            className="text-hl-gold text-[10px] hover:underline cursor-pointer"
          >
            + Link clock
          </button>
        )}
        {isGm && showLinkPicker && (
          <div className="flex flex-wrap gap-1">
            {unlinkedClocks.map(c => (
              <button
                key={c.id}
                onClick={() => handleLink(c.id)}
                className="bg-hl-inset border border-hl-border text-hl-text-2 text-[10px] px-2 py-0.5 rounded hover:border-hl-gold hover:text-hl-gold cursor-pointer"
              >
                {c.name}
              </button>
            ))}
            <button
              onClick={() => setShowLinkPicker(false)}
              className="text-hl-muted text-[10px] hover:text-hl-text-2 cursor-pointer"
            >
              Cancel
            </button>
          </div>
        )}
      </div>
    </div>
  )
}
