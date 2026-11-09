import { useSheet } from '../../../context/SheetContext'
import type { SchemaField } from '../../../services/sheets'
import { FieldLabel } from './FieldLabel'

const CW = 104, CH = 56, GX = 26, GY = 30

export function GridField({ field, path }: { field: SchemaField; path: string }) {
  const { values, updateField, canEdit } = useSheet()
  const rows = field.rows ?? 0
  const cols = field.cols ?? 0
  const cells = field.cells ?? []
  const connections = field.connections ?? []

  const width = cols * CW + (cols - 1) * GX
  const height = rows * CH + (rows - 1) * GY
  const cx = (col: number) => (col - 1) * (CW + GX) + CW / 2
  const cy = (row: number) => (row - 1) * (CH + GY) + CH / 2

  return (
    <div className="mb-3">
      <FieldLabel text={field.label} />
      <div className="overflow-x-auto">
        {/* mx-auto centers the fixed-width board; still scrolls if the section is narrower */}
        <div className="relative mx-auto" style={{ width, height }}>
        <svg width={width} height={height} className="absolute inset-0 pointer-events-none">
          {connections.map((conn, i) => (
            <line key={i}
              x1={cx(conn[0][1])} y1={cy(conn[0][0])}
              x2={cx(conn[1][1])} y2={cy(conn[1][0])}
              stroke="var(--hl-border-mid)" strokeWidth="2" />
          ))}
        </svg>
        {cells.map(cell => {
          const p = `${path}.r${cell.row}c${cell.col}`
          const on = cell.fixed ? true : values.get(p) === true
          const click = () => { if (canEdit && !cell.fixed) updateField(p, on ? null : true) }
          return (
            <div key={`${cell.row}-${cell.col}`}
              onClick={click}
              className={`absolute rounded-[5px] border box-border ${
                cell.fixed ? 'bg-hl-gold-bg border-hl-gold' : 'bg-hl-inset border-hl-border'
              } ${canEdit && !cell.fixed ? 'cursor-pointer' : ''}`}
              style={{ left: (cell.col - 1) * (CW + GX), top: (cell.row - 1) * (CH + GY), width: CW, height: CH, padding: '6px 6px 6px 22px' }}>
              <span className={`absolute top-1.5 left-1.5 w-3 h-3 rounded-[3px] border inline-block ${
                on ? 'bg-hl-gold border-hl-gold' : 'border-hl-border-mid'
              }`} />
              {cell.label && <div className={`text-[10px] font-semibold leading-tight ${cell.fixed ? 'text-hl-gold' : 'text-hl-text'}`}>{cell.label}</div>}
              {cell.description && <div className="text-hl-subtle text-[8.5px] leading-tight mt-0.5">{cell.description}</div>}
            </div>
          )
        })}
        </div>
      </div>
    </div>
  )
}
