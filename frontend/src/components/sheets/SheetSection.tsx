import type { SchemaField, SchemaSection } from '../../services/sheets'
import { TextField } from './fields/TextField'
import { NumberField } from './fields/NumberField'
import { CheckboxField } from './fields/CheckboxField'
import { CheckboxGroupField } from './fields/CheckboxGroupField'
import { RadioField } from './fields/RadioField'
import { BadgeSetField } from './fields/BadgeSetField'
import { TrackField } from './fields/TrackField'
import { DualTrackField } from './fields/DualTrackField'
import { NotesField } from './fields/NotesField'
import { OptionListField } from './fields/OptionListField'
import { GridField } from './fields/GridField'
import { XpSectionField } from './fields/XpSectionField'
import { RepeatableField } from './fields/RepeatableField'
import { LabelField } from './fields/LabelField'
import { TextTableField } from './fields/TextTableField'
import { ClockField } from './fields/ClockField'
import { TriangleToggleField } from './fields/TriangleToggleField'

// Field types that need the full row width (their own internal layout is wide),
// so they span both columns even inside a two-column stat block.
const WIDE_TYPES = new Set(['grid', 'option-list', 'repeatable', 'xp-section', 'notes', 'section', 'text-table'])

/**
 * Renders a section's fields. A section that holds stat tracks (`track` or
 * `dual-track`) is treated as a stat block and laid out in two columns so
 * compact stats like rep/turf/hold/heat/wanted/coin read side by side; wide
 * field types still span the full row. Sections without tracks stack normally.
 */
function renderFields(fields: SchemaField[]) {
  const isStatBlock = fields.some(f => f.type === 'track' || f.type === 'dual-track')
  if (!isStatBlock) {
    return fields.map(f => <FieldView key={f.id} field={f} path={f.id} />)
  }
  return (
    <div className="grid grid-cols-2 gap-x-4">
      {fields.map(f => (
        <div key={f.id} className={WIDE_TYPES.has(f.type) ? 'col-span-2' : undefined}>
          <FieldView field={f} path={f.id} />
        </div>
      ))}
    </div>
  )
}

/**
 * Dispatches a field to its component by `type`. `path` is the field's full
 * fieldPath. Sections are transparent (children render at their own ids).
 * Declared as a hoisted function so the RepeatableField ↔ FieldView import
 * cycle resolves at runtime.
 */
export function FieldView({ field, path }: { field: SchemaField; path: string }) {
  switch (field.type) {
    case 'section':
      return (
        <div className="mb-3">
          {field.label && <div className="text-hl-text-2 text-[10px] tracking-[1px] uppercase mb-2">{field.label}</div>}
          <div className="flex flex-col">
            {renderFields(field.fields ?? [])}
          </div>
        </div>
      )
    case 'text': return <TextField field={field} path={path} />
    case 'number': return <NumberField field={field} path={path} />
    case 'checkbox': return <CheckboxField field={field} path={path} />
    case 'checkbox-group': return <CheckboxGroupField field={field} path={path} />
    case 'radio': return <RadioField field={field} path={path} />
    case 'badge-set': return <BadgeSetField field={field} path={path} />
    case 'track': return <TrackField field={field} path={path} />
    case 'dual-track': return <DualTrackField field={field} path={path} />
    case 'notes': return <NotesField field={field} path={path} />
    case 'option-list': return <OptionListField field={field} path={path} />
    case 'grid': return <GridField field={field} path={path} />
    case 'xp-section': return <XpSectionField field={field} path={path} />
    case 'repeatable': return <RepeatableField field={field} path={path} />
    case 'text-table': return <TextTableField field={field} path={path} />
    case 'clock': return <ClockField field={field} path={path} />
    case 'triangle-toggle': return <TriangleToggleField field={field} path={path} />
    case 'label': return <LabelField text={field.label ?? String(field.default ?? '')} />
    default: return <div className="text-hl-red text-[11px]">Unknown field type: {field.type}</div>
  }
}

export function SheetSection({ section }: { section: SchemaSection }) {
  return (
    <div className="bg-hl-surface border border-hl-border rounded-lg p-4 mb-3">
      {section.label && (
        <div className="text-hl-gold text-[11px] tracking-[2px] uppercase mb-3 border-b border-hl-border pb-2">
          {section.label}
        </div>
      )}
      {renderFields(section.fields)}
    </div>
  )
}
