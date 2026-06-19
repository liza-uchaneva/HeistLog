// frontend/src/components/ClockList.tsx
import { useState } from 'react'
import { useQueryClient } from '@tanstack/react-query'
import { api } from '../services/api'
import type { ClockDto, GameDetailDto } from '../services/api'
import { ClockWidget } from './ClockWidget'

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
    if (!confirm('Delete all temporary clocks? This cannot be undone.')) return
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
    <div className="bg-[#1a1a24] border border-[#2a2a35] rounded px-3 py-2.5">
      <div className="flex items-center justify-between mb-1">
        <div className="text-[#6b6b7a] text-[10px] tracking-[1px] uppercase">
          Clocks
        </div>
        {isGm && clocks.some(c => c.isTemporary) && (
          <button
            onClick={handleDeleteTemporary}
            className="text-[#c87070] text-[10px] hover:text-red-400 cursor-pointer"
          >
            Clean all temporary
          </button>
        )}
      </div>

      <div className="flex gap-1 text-[10px] mb-2">
        {(['all', 'global', 'temporary'] as const).map(f => (
          <button
            key={f}
            onClick={() => setFilter(f)}
            className={`px-2 py-0.5 rounded capitalize cursor-pointer ${
              filter === f
                ? 'bg-[#2a2218] border border-[#3a3020] text-[#c8a96e]'
                : 'text-[#6b6b7a] hover:text-[#a0a0b8]'
            }`}
          >
            {f === 'global' ? 'Global' : f === 'temporary' ? 'Temporary' : 'All'}
          </button>
        ))}
      </div>

      {filteredClocks.length === 0 && !showCreate && (
        <div className="text-[#3a3a4a] text-[10px] text-center py-2">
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
          submitLabel="Add Clock"
        />
      )}

      {/* Add Clock button (GM only) */}
      {isGm && !showCreate && editingId === null && (
        <button
          onClick={openCreate}
          className="mt-1 text-[#c8a96e] text-[10px] hover:underline cursor-pointer"
        >
          + Add Clock
        </button>
      )}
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
      className="flex flex-col gap-2 bg-[#13131c] border border-[#2a2a35] rounded px-3 py-2.5"
    >
      {/* Name */}
      <div className="flex flex-col gap-0.5">
        <label className="text-[#6b6b7a] text-[9px] uppercase tracking-[1px]">Name</label>
        <input
          type="text"
          value={form.name}
          onChange={(e) => onChange({ ...form, name: e.target.value })}
          required
          className="bg-[#1a1a24] border border-[#2a2a35] rounded px-2 py-1 text-[#e8e8f0] text-[11px] outline-none focus:border-[#3a3a4a]"
        />
      </div>

      {/* Segments */}
      <div className="flex gap-3">
        <div className="flex flex-col gap-0.5 flex-1">
          <label className="text-[#6b6b7a] text-[9px] uppercase tracking-[1px]">Segments</label>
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
            className="bg-[#1a1a24] border border-[#2a2a35] rounded px-2 py-1 text-[#e8e8f0] text-[11px] outline-none"
          >
            {SEGMENT_OPTIONS.map((n) => (
              <option key={n} value={n}>{n}</option>
            ))}
          </select>
        </div>

        {/* Current value */}
        <div className="flex flex-col gap-0.5 flex-1">
          <label className="text-[#6b6b7a] text-[9px] uppercase tracking-[1px]">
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
            className="bg-[#1a1a24] border border-[#2a2a35] rounded px-2 py-1 text-[#e8e8f0] text-[11px] outline-none"
          />
        </div>
      </div>

      {/* Visible to players */}
      <label className="flex items-center gap-2 cursor-pointer">
        <input
          type="checkbox"
          checked={form.isVisibleToPlayers}
          onChange={(e) => onChange({ ...form, isVisibleToPlayers: e.target.checked })}
          className="accent-[#c8a96e]"
        />
        <span className="text-[#a0a0b8] text-[10px]">Visible to players</span>
      </label>

      {/* Temporary */}
      <label className="flex items-center gap-1.5 text-[10px] text-[#a0a0b8] cursor-pointer">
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
          className="bg-[#2a2218] border border-[#3a3020] text-[#c8a96e] text-[10px] px-3 py-1 rounded hover:bg-[#3a3020] transition-colors cursor-pointer"
        >
          {submitLabel}
        </button>
        <button
          type="button"
          onClick={onCancel}
          className="text-[#6b6b7a] text-[10px] hover:text-[#a0a0b8] transition-colors cursor-pointer"
        >
          Cancel
        </button>
      </div>
    </form>
  )
}
