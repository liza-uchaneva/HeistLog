// frontend/src/components/ClockList.tsx
import { useState } from 'react'
import { useQueryClient } from '@tanstack/react-query'
import { api } from '../services/api'
import type { ClockDto, GameDetailDto } from '../services/api'
import { ClockWidget } from './ClockWidget'
import { useConfirm } from '../hooks/useConfirm'

interface ClockListProps {
  gameId: string
  clocks: ClockDto[]
  isGm: boolean
}

interface ClockFormState {
  name: string
  segmentCount: number
  currentValue: number
  isVisibleToPlayers: boolean
  isTemporary: boolean
}

const DEFAULT_FORM: ClockFormState = {
  name: '',
  segmentCount: 6,
  currentValue: 0,
  isVisibleToPlayers: true,
  isTemporary: false,
}

const SEGMENT_OPTIONS = [4, 6, 8, 10, 12]

export function ClockList({ gameId, clocks, isGm }: ClockListProps) {
  const queryClient = useQueryClient()
  const gameQueryKey = ['game', gameId]

  const [showCreate, setShowCreate] = useState(false)
  const [editingId, setEditingId] = useState<string | null>(null)
  const [form, setForm] = useState<ClockFormState>(DEFAULT_FORM)
  const [filter, setFilter] = useState<'all' | 'global' | 'temporary'>('all')
  const { confirm, confirmDialog } = useConfirm()

  function openCreate() {
    setEditingId(null)
    setForm(DEFAULT_FORM)
    setShowCreate(true)
  }

  function openEdit(clock: ClockDto) {
    setShowCreate(false)
    setEditingId(clock.id)
    setForm({
      name: clock.name,
      segmentCount: clock.segmentCount,
      currentValue: clock.currentValue,
      isVisibleToPlayers: clock.isVisibleToPlayers,
      isTemporary: clock.isTemporary,
    })
  }

  function closeForm() {
    setShowCreate(false)
    setEditingId(null)
    setForm(DEFAULT_FORM)
  }

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault()
    if (editingId) {
      await api.updateClock(gameId, editingId, form)
    } else {
      await api.createClock(gameId, form)
    }
    // The GM's own view updates via the REST response reflected in cache
    // (other clients update via SignalR). Optimistically close the form.
    closeForm()
  }

  async function handleIncrement(clock: ClockDto) {
    const updated = await api.incrementClock(gameId, clock.id)
    // Patch own cache immediately (SignalR updates others)
    queryClient.setQueryData<GameDetailDto>(gameQueryKey, (old) =>
      old
        ? { ...old, clocks: old.clocks.map((c) => (c.id === updated.id ? updated : c)) }
        : old
    )
  }

  async function handleDecrement(clock: ClockDto) {
    const updated = await api.decrementClock(gameId, clock.id)
    queryClient.setQueryData<GameDetailDto>(gameQueryKey, (old) =>
      old
        ? { ...old, clocks: old.clocks.map((c) => (c.id === updated.id ? updated : c)) }
        : old
    )
  }

  async function handleDelete(clock: ClockDto) {
    await api.deleteClock(gameId, clock.id)
    queryClient.setQueryData<GameDetailDto>(gameQueryKey, (old) =>
      old ? { ...old, clocks: old.clocks.filter((c) => c.id !== clock.id) } : old
    )
  }

  async function handleDeleteTemporary() {
    if (!(await confirm({ title: 'Clear temporary clocks?', message: "All temporary clocks will be deleted. This can't be undone.", confirmLabel: 'Clear' }))) return
    await api.deleteTemporaryClocks(gameId)
    queryClient.setQueryData<GameDetailDto>(gameQueryKey, (old) =>
      old ? { ...old, clocks: old.clocks.filter((c) => !c.isTemporary) } : old
    )
  }

  const filteredClocks = clocks.filter(c => {
    if (filter === 'global') return !c.isTemporary
    if (filter === 'temporary') return c.isTemporary
    return true
  })

  const maxCurrentValue = form.segmentCount

  return (
    <div className="bg-hl-surface border border-hl-border rounded px-3 py-2.5">
      {/* Filter tabs, with "Clear temporary clocks" on the same row (GM only). */}
      <div className="flex items-center justify-between gap-2 mb-2">
        <div className="flex gap-1 text-[10px]">
          {(['all', 'global', 'temporary'] as const).map(f => (
            <button
              key={f}
              onClick={() => setFilter(f)}
              className={`px-2 py-0.5 rounded capitalize cursor-pointer ${
                filter === f
                  ? 'bg-hl-gold-bg border border-hl-gold-border text-hl-gold'
                  : 'text-hl-muted hover:text-hl-text-2'
              }`}
            >
              {f === 'global' ? 'Global' : f === 'temporary' ? 'Temporary' : 'All'}
            </button>
          ))}
        </div>
        {isGm && clocks.some(c => c.isTemporary) && (
          <button
            onClick={handleDeleteTemporary}
            className="text-hl-red text-[10px] hover:text-red-400 cursor-pointer"
          >
            Clear temporary clocks
          </button>
        )}
      </div>

      {filteredClocks.length === 0 && !showCreate && (
        <div className="text-hl-border-mid text-[10px] text-center py-2">
          No clocks yet.
        </div>
      )}

      {/* Clock grid */}
      {filteredClocks.length > 0 && (
        <div className="grid gap-4 mb-2 justify-center" style={{ gridTemplateColumns: 'repeat(3, min-content)' }}>
          {filteredClocks.map((clock) =>
            editingId === clock.id ? (
              <div key={clock.id} className="w-full">
                <ClockForm
                  form={form}
                  onChange={setForm}
                  onSubmit={handleSubmit}
                  onCancel={closeForm}
                  maxCurrentValue={maxCurrentValue}
                  submitLabel="Save"
                />
              </div>
            ) : (
              <ClockWidget
                key={clock.id}
                clock={clock}
                isGm={isGm}
                onIncrement={() => handleIncrement(clock)}
                onDecrement={() => handleDecrement(clock)}
                onEdit={() => openEdit(clock)}
                onDelete={() => handleDelete(clock)}
              />
            )
          )}
        </div>
      )}

      {/* Inline create form */}
      {showCreate && (
        <ClockForm
          form={form}
          onChange={setForm}
          onSubmit={handleSubmit}
          onCancel={closeForm}
          maxCurrentValue={maxCurrentValue}
          submitLabel="Add clock"
        />
      )}

      {/* Add Clock button (GM only) */}
      {isGm && !showCreate && editingId === null && (
        <button
          onClick={openCreate}
          className="mt-1 text-hl-gold text-[10px] hover:underline cursor-pointer"
        >
          + Add clock
        </button>
      )}
      {confirmDialog}
    </div>
  )
}

// ── Inline form ───────────────────────────────────────────────────────────────

interface ClockFormProps {
  form: ClockFormState
  onChange: (form: ClockFormState) => void
  onSubmit: (e: React.FormEvent) => void
  onCancel: () => void
  maxCurrentValue: number
  submitLabel: string
}

function ClockForm({ form, onChange, onSubmit, onCancel, maxCurrentValue, submitLabel }: ClockFormProps) {
  return (
    <form
      onSubmit={onSubmit}
      className="flex flex-col gap-2 bg-hl-inset border border-hl-border rounded px-3 py-2.5"
    >
      {/* Name */}
      <div className="flex flex-col gap-0.5">
        <label className="text-hl-muted text-[9px] uppercase tracking-[1px]">Name</label>
        <input
          type="text"
          value={form.name}
          onChange={(e) => onChange({ ...form, name: e.target.value })}
          required
          className="bg-hl-surface border border-hl-border rounded px-2 py-1 text-hl-text text-[11px] outline-none focus:border-hl-border-mid"
        />
      </div>

      {/* Segments */}
      <div className="flex gap-3">
        <div className="flex flex-col gap-0.5 flex-1">
          <label className="text-hl-muted text-[9px] uppercase tracking-[1px]">Segments</label>
          <select
            value={form.segmentCount}
            onChange={(e) => {
              const seg = Number(e.target.value)
              onChange({
                ...form,
                segmentCount: seg,
                currentValue: Math.min(form.currentValue, seg),
              })
            }}
            className="bg-hl-surface border border-hl-border rounded px-2 py-1 text-hl-text text-[11px] outline-none"
          >
            {SEGMENT_OPTIONS.map((n) => (
              <option key={n} value={n}>{n}</option>
            ))}
          </select>
        </div>

        {/* Current value */}
        <div className="flex flex-col gap-0.5 flex-1">
          <label className="text-hl-muted text-[9px] uppercase tracking-[1px]">
            Current (0–{maxCurrentValue})
          </label>
          <input
            type="number"
            min={0}
            max={maxCurrentValue}
            value={form.currentValue}
            onChange={(e) =>
              onChange({ ...form, currentValue: Math.min(Number(e.target.value), maxCurrentValue) })
            }
            className="bg-hl-surface border border-hl-border rounded px-2 py-1 text-hl-text text-[11px] outline-none"
          />
        </div>
      </div>

      {/* Visible to players */}
      <label className="flex items-center gap-2 cursor-pointer">
        <input
          type="checkbox"
          checked={form.isVisibleToPlayers}
          onChange={(e) => onChange({ ...form, isVisibleToPlayers: e.target.checked })}
          className="accent-hl-gold"
        />
        <span className="text-hl-text-2 text-[10px]">Visible to players</span>
      </label>

      {/* Temporary */}
      <label className="flex items-center gap-1.5 text-[10px] text-hl-text-2 cursor-pointer">
        <input
          type="checkbox"
          checked={form.isTemporary}
          onChange={e => onChange({ ...form, isTemporary: e.target.checked })}
          className="cursor-pointer"
        />
        Temporary
      </label>

      {/* Actions */}
      <div className="flex gap-2 pt-0.5">
        <button
          type="submit"
          className="bg-hl-gold-bg border border-hl-gold-border text-hl-gold text-[10px] px-3 py-1 rounded hover:bg-hl-gold-border transition-colors cursor-pointer"
        >
          {submitLabel}
        </button>
        <button
          type="button"
          onClick={onCancel}
          className="text-hl-muted text-[10px] hover:text-hl-text-2 transition-colors cursor-pointer"
        >
          Cancel
        </button>
      </div>
    </form>
  )
}
