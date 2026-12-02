// frontend/src/components/links/EntityLinks.tsx
// Every link touching one person or faction, in and out. Used on the faction page and on person
// cards. The GM adds, edits and deletes links here; players see the same list without controls
// (the server already left out hidden links).
import { useState } from 'react'
import { Link } from 'react-router-dom'
import type { EntityLinkDto, EntityLinkInput } from '../../services/links'
import { useConfirm } from '../../hooks/useConfirm'
import { LINK_COLORS, linkColorVar, type LinkColor } from './linkColors'
import { entityHref } from './entityHref'

export interface LinkTargets {
  factions: { id: string; name: string }[]
  people: { id: string; name: string }[]
}

interface EntityLinksProps {
  gameId: string
  selfId: string
  links: EntityLinkDto[]
  targets: LinkTargets // the caller leaves selfId out
  isGm: boolean
  onCreate: (body: EntityLinkInput) => Promise<void>
  onUpdate: (linkId: string, body: EntityLinkInput) => Promise<void>
  onDelete: (linkId: string) => Promise<void>
}


// What the form edits: always relative to this faction.
interface Draft {
  otherId: string
  direction: 'out' | 'in'
  label: string
  color: LinkColor
  isMutual: boolean
  isHidden: boolean
}

const inputClass =
  'bg-hl-surface border border-hl-border rounded px-2 py-1 text-hl-text text-[11px] outline-none focus:border-hl-border-mid'

export function EntityLinks({
  gameId, selfId, links, targets, isGm, onCreate, onUpdate, onDelete,
}: EntityLinksProps) {
  const hasTargets = targets.factions.length + targets.people.length > 0
  // null = no form open; 'new' = adding; otherwise the id of the link being edited.
  const [editing, setEditing] = useState<string | null>(null)
  const { confirm, confirmDialog } = useConfirm()

  function toInput(d: Draft): EntityLinkInput {
    return {
      fromId: d.direction === 'out' ? selfId : d.otherId,
      toId: d.direction === 'out' ? d.otherId : selfId,
      label: d.label.trim(),
      color: d.color,
      isMutual: d.isMutual,
      isHiddenFromPlayers: d.isHidden,
    }
  }

  const otherName = (l: EntityLinkDto) => (
    <Link
      to={entityHref(gameId, l.otherKind, l.otherId)}
      className={`hover:underline ${l.otherIsHidden ? 'text-hl-muted' : 'text-hl-text-2'}`}
    >
      {l.otherName}
      {l.otherIsHidden && <span className="text-hl-red text-[9px]"> (hidden)</span>}
    </Link>
  )

  return (
    <div>
      <div className="flex items-center justify-between mb-1.5">
        <div className="text-hl-muted text-[9px] uppercase tracking-[1px]">Links</div>
        {isGm && editing === null && hasTargets && (
          <button
            type="button"
            onClick={() => setEditing('new')}
            className="text-hl-gold text-[10px] hover:underline cursor-pointer"
          >
            + Add link
          </button>
        )}
      </div>

      {links.length === 0 && editing !== 'new' && (
        <div className="text-hl-border-mid text-[10px]">
          {isGm && !hasTargets ? 'Nothing to link to yet.' : 'No links yet.'}
        </div>
      )}

      <div className="flex flex-col gap-1">
        {links.map(l =>
          editing === l.id ? (
            <LinkForm
              key={l.id}
              initial={{
                otherId: l.otherId, direction: l.direction, label: l.label,
                color: l.color, isMutual: l.isMutual, isHidden: l.isHiddenFromPlayers,
              }}
              targets={targets}
              onSave={async d => { await onUpdate(l.id, toInput(d)); setEditing(null) }}
              onCancel={() => setEditing(null)}
            />
          ) : (
            <div key={l.id} className={`flex items-center gap-2 text-[10px] ${l.isHiddenFromPlayers ? 'opacity-70' : ''}`}>
              <span
                className="w-2 h-2 rounded-full shrink-0"
                style={{ backgroundColor: linkColorVar(l.color) }}
                aria-hidden
              />
              <span className="flex-1 min-w-0 truncate">
                {l.direction === 'in' && !l.isMutual ? (
                  <>
                    <span className="text-hl-muted">← </span>
                    <span style={{ color: linkColorVar(l.color) }}>{l.label}</span>
                    <span className="text-hl-muted"> — </span>
                    {otherName(l)}
                  </>
                ) : (
                  <>
                    <span style={{ color: linkColorVar(l.color) }}>{l.label}</span>
                    <span className="text-hl-muted">{l.isMutual ? ' ↔ ' : ' → '}</span>
                    {otherName(l)}
                  </>
                )}
              </span>
              {l.isHiddenFromPlayers && (
                <span className="text-[9px] px-1 py-0.5 bg-hl-red-bg border border-hl-red-border text-hl-red rounded">hidden</span>
              )}
              {isGm && editing === null && (
                <>
                  <button
                    type="button"
                    onClick={() => setEditing(l.id)}
                    aria-label={`Edit link "${l.label}"`}
                    className="text-hl-border-mid hover:text-hl-text-2 cursor-pointer"
                  >
                    ✎
                  </button>
                  <button
                    type="button"
                    onClick={async () => {
                      if (!(await confirm({ title: `Delete link "${l.label}"?` }))) return
                      await onDelete(l.id)
                    }}
                    aria-label={`Delete link "${l.label}"`}
                    className="text-hl-border-mid hover:text-red-400 cursor-pointer"
                  >
                    ✕
                  </button>
                </>
              )}
            </div>
          )
        )}
      </div>

      {editing === 'new' && (
        <div className="mt-1.5">
          <LinkForm
            initial={{ otherId: targets.factions[0]?.id ?? targets.people[0]?.id ?? '', direction: 'out', label: '', color: 'grey', isMutual: false, isHidden: false }}
            targets={targets}
            onSave={async d => { await onCreate(toInput(d)); setEditing(null) }}
            onCancel={() => setEditing(null)}
          />
        </div>
      )}
      {confirmDialog}
    </div>
  )
}

function LinkForm({ initial, targets, onSave, onCancel }: {
  initial: Draft
  targets: LinkTargets
  onSave: (d: Draft) => Promise<void>
  onCancel: () => void
}) {
  const [d, setD] = useState<Draft>(initial)
  const [error, setError] = useState<string | null>(null)
  const set = (patch: Partial<Draft>) => setD(prev => ({ ...prev, ...patch }))

  return (
    <form
      onSubmit={async e => {
        e.preventDefault()
        if (!d.label.trim() || !d.otherId) return
        try {
          setError(null)
          await onSave(d)
        } catch (err) {
          setError(err instanceof Error ? err.message : 'Could not save the link.')
        }
      }}
      className="flex flex-col gap-2 bg-hl-inset border border-hl-border rounded px-3 py-2.5"
    >
      <div className="flex flex-wrap gap-2">
        <select
          value={d.direction}
          onChange={e => set({ direction: e.target.value as 'out' | 'in' })}
          aria-label="Direction"
          className={inputClass}
        >
          <option value="out">To →</option>
          <option value="in">From ←</option>
        </select>
        <select
          value={d.otherId}
          onChange={e => set({ otherId: e.target.value })}
          aria-label="Linked to"
          className={`${inputClass} flex-1 min-w-[8rem]`}
        >
          {targets.factions.length > 0 && (
            <optgroup label="Factions">
              {targets.factions.map(o => <option key={o.id} value={o.id}>{o.name}</option>)}
            </optgroup>
          )}
          {targets.people.length > 0 && (
            <optgroup label="People">
              {targets.people.map(o => <option key={o.id} value={o.id}>{o.name}</option>)}
            </optgroup>
          )}
        </select>
      </div>
      <input
        type="text"
        value={d.label}
        onChange={e => set({ label: e.target.value })}
        maxLength={100}
        required
        autoFocus
        aria-label="Link text"
        placeholder={d.direction === 'out' ? 'e.g. owes money to' : 'e.g. secretly funds'}
        className={inputClass}
      />
      <div className="flex flex-wrap items-center gap-3">
        <div className="flex gap-1.5" role="radiogroup" aria-label="Colour">
          {LINK_COLORS.map(c => (
            <button
              key={c}
              type="button"
              role="radio"
              aria-checked={d.color === c}
              aria-label={c}
              title={c}
              onClick={() => set({ color: c })}
              className={`w-4 h-4 rounded-full cursor-pointer ${
                d.color === c ? 'ring-2 ring-offset-2 ring-offset-hl-inset ring-hl-text-2' : ''
              }`}
              style={{ backgroundColor: linkColorVar(c) }}
            />
          ))}
        </div>
        <label className="flex items-center gap-1 text-hl-text-2 text-[10px] cursor-pointer">
          <input type="checkbox" checked={d.isMutual} onChange={e => set({ isMutual: e.target.checked })} />
          Mutual
        </label>
        <label className="flex items-center gap-1 text-hl-text-2 text-[10px] cursor-pointer">
          <input type="checkbox" checked={d.isHidden} onChange={e => set({ isHidden: e.target.checked })} />
          Hidden from players
        </label>
      </div>
      {error && <div className="text-hl-red text-[10px]">{error}</div>}
      <div className="flex gap-2">
        <button type="submit" className="bg-hl-gold-bg border border-hl-gold-border text-hl-gold text-[10px] px-3 py-1 rounded hover:bg-hl-gold-border cursor-pointer">
          Save
        </button>
        <button type="button" onClick={onCancel} className="text-hl-muted text-[10px] hover:text-hl-text-2 cursor-pointer">
          Cancel
        </button>
      </div>
    </form>
  )
}
