// frontend/src/components/factions/status.ts
// The −3..+3 status scale shared by crew status, relationships and (later) the map.
import type { CSSProperties } from 'react'

export const STATUS_VALUES = [-3, -2, -1, 0, 1, 2, 3] as const
export type StatusValue = (typeof STATUS_VALUES)[number]

export const STATUS_LABELS: Record<StatusValue, string> = {
  [-3]: 'At war',
  [-2]: 'Hostile',
  [-1]: 'Unfriendly',
  0: 'Neutral',
  1: 'Helpful',
  2: 'Friendly',
  3: 'Allied',
}

function clamp(v: number): StatusValue {
  return Math.max(-3, Math.min(3, Math.round(v))) as StatusValue
}

// "+2", "0", "−3" (a real minus sign).
export function formatStatusNumber(v: number): string {
  const n = clamp(v)
  return n > 0 ? `+${n}` : n < 0 ? `−${-n}` : '0'
}

// "+2 Friendly", "0 Neutral", "−3 At war".
export function formatStatus(v: number): string {
  return `${formatStatusNumber(v)} ${STATUS_LABELS[clamp(v)]}`
}

// Red below zero, gray at zero, green above; stronger values look bolder.
export function statusColorVar(v: number): string {
  const n = clamp(v)
  return n < 0 ? 'var(--hl-red)' : n > 0 ? 'var(--hl-green)' : 'var(--hl-muted)'
}

export function statusStyle(v: number): CSSProperties {
  const n = clamp(v)
  const color = statusColorVar(n)
  const alpha = [0.08, 0.15, 0.3, 0.45][Math.abs(n)]
  return {
    color,
    borderColor: color,
    backgroundColor: `color-mix(in oklch, ${color} ${Math.round(alpha * 100)}%, transparent)`,
  }
}
