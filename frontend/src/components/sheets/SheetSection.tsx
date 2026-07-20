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
            {(field.fields ?? []).map(child => (
              <FieldView key={child.id} field={child} path={child.id} />
            ))}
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
      {section.fields.map(f => (
        <FieldView key={f.id} field={f} path={f.id} />
      ))}
    </div>
  )
}
