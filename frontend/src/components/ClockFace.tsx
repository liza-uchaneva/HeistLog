// frontend/src/components/ClockFace.tsx

interface ClockFaceProps {
  segmentCount: number
  currentValue: number
  size: number
  color: string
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

export function ClockFace({ segmentCount, currentValue, size, color }: ClockFaceProps) {
  const degPerSeg = 360 / segmentCount

  return (
    <svg viewBox="0 0 100 100" width={size} height={size}>
      {Array.from({ length: segmentCount }, (_, i) => {
        const startDeg = -90 + degPerSeg * i + GAP_DEG
        const endDeg = -90 + degPerSeg * (i + 1) - GAP_DEG
        const filled = i < currentValue
        return (
          <path
            key={i}
            d={segmentPath(startDeg, endDeg)}
            fill={filled ? color : 'var(--hl-surface)'}
            stroke="var(--hl-border)"
            strokeWidth="1"
          />
        )
      })}
    </svg>
  )
}
