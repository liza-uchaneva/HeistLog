const COLORS = new Set(['gold', 'blue', 'red', 'green', 'purple'])

/** CSS variable for a template color name (clock, triangle-toggle); unknown/missing → gold. */
export function fieldColorVar(color?: string): string {
  return `var(--hl-${color && COLORS.has(color) ? color : 'gold'})`
}
