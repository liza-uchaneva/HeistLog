import { useLayoutEffect, useRef } from 'react'
import { useField } from '../../../context/SheetContext'
import type { SchemaField, TableCell } from '../../../services/sheets'
import { FieldLabel } from './FieldLabel'

/**
 * Rows of editable text cells where every row has its own layout (cell count,
 * relative widths). Row label sits left as a badge, note in a fixed right column.
 * Each cell saves at `{path}.{rowId}.{cellId}`; clearing a cell deletes its value.
 */
export function TextTableField({ field, path }: { field: SchemaField; path: string }) {
  const rows = field.tableRows ?? []
  const anyNote = rows.some(r => r.note)
  const anyLabel = rows.some(r => r.label)

  return (
    <div className="mb-2">
      <FieldLabel text={field.label} />
      <div className="flex flex-col gap-1.5">
        {rows.map(row => (
          <div key={row.id} className="flex flex-col gap-0.5">
            <div className="flex items-stretch gap-1.5">
              {anyLabel && (
                <div className="w-6 shrink-0 flex items-center justify-center rounded-[3px] border border-hl-gold-border bg-hl-gold-bg text-[12px] font-semibold text-hl-gold">
                  {row.label}
                </div>
              )}
              <div className="flex flex-1 min-w-0 gap-1.5">
                {row.cells.map(cell => (
                  <Cell key={cell.id} cell={cell} path={`${path}.${row.id}.${cell.id}`} />
                ))}
              </div>
              {anyNote && (
                <div className="w-24 shrink-0 flex items-center pl-1 text-[11px] text-hl-text-2">{row.note}</div>
              )}
            </div>
            {row.description && (
              <div className={`text-[10px] text-hl-muted ${anyLabel ? 'ml-[30px]' : ''}`}>{row.description}</div>
            )}
          </div>
        ))}
      </div>
    </div>
  )
}

function Cell({ cell, path }: { cell: TableCell; path: string }) {
  const { value, setValue, canEdit } = useField(path)
  const ref = useRef<HTMLTextAreaElement>(null)
  const text = (value as string) ?? ''

  // Start one line tall and grow with the content.
  useLayoutEffect(() => {
    const el = ref.current
    if (!el) return
    el.style.height = 'auto'
    el.style.height = `${el.scrollHeight}px`
  }, [text])

  return (
    <div className="flex min-w-0 flex-col gap-0.5" style={{ flex: cell.width ?? 1 }}>
      {cell.label && <span className="text-[9px] uppercase tracking-[1px] text-hl-muted">{cell.label}</span>}
      <textarea
        ref={ref}
        rows={1}
        value={text}
        placeholder={cell.placeholder}
        readOnly={!canEdit}
        onChange={e => setValue(e.target.value === '' ? null : e.target.value)}
        className="w-full resize-none overflow-hidden rounded-[3px] border border-hl-border bg-hl-inset px-2 py-1.5 text-[12px] text-hl-text outline-none placeholder:text-hl-icon focus:border-hl-gold-border read-only:opacity-80"
      />
    </div>
  )
}
