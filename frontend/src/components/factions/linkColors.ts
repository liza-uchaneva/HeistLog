// frontend/src/components/factions/linkColors.ts
// The fixed palette for faction links (the server accepts exactly these names).

export const LINK_COLORS = ['red', 'amber', 'green', 'blue', 'purple', 'grey'] as const
export type LinkColor = (typeof LINK_COLORS)[number]

const VARS: Record<LinkColor, string> = {
  red: 'var(--hl-red)',
  amber: 'var(--hl-gold)',
  green: 'var(--hl-green)',
  blue: 'var(--hl-blue)',
  purple: 'var(--hl-purple)',
  grey: 'var(--hl-muted)',
}

export function linkColorVar(c: string | null | undefined): string {
  return VARS[c as LinkColor] ?? 'var(--hl-muted)'
}
