// frontend/src/components/PlayersPanel.tsx
import { useRef, useState, useEffect, useCallback } from 'react'
import Draggable from 'react-draggable'
import type { DraggableData, DraggableEvent } from 'react-draggable'
import type { ParticipantDto } from '../services/api'

interface PlayersPanelProps {
  gameId: string
  participants: ParticipantDto[]
  topOffset?: number  // min Y = bottom of the top bar (px)
}

interface PanelState {
  x: number
  y: number
  collapsed: boolean
}

const DEFAULT_STATE: PanelState = { x: 16, y: 16, collapsed: false }

function loadState(gameId: string): PanelState {
  try {
    const raw = localStorage.getItem(`heistlog:panel:${gameId}`)
    if (raw) return { ...DEFAULT_STATE, ...JSON.parse(raw) }
  } catch {
    // ignore read failures (e.g. private browsing)
  }
  return { ...DEFAULT_STATE }
}

function saveState(gameId: string, state: PanelState) {
  try {
    localStorage.setItem(`heistlog:panel:${gameId}`, JSON.stringify(state))
  } catch {
    // ignore write failures (e.g. quota exceeded)
  }
}

function RoleBadge({ role }: { role: string }) {
  const isGm = role === 'GM'
  return (
    <span
      className={`text-[10px] px-1.5 py-0.5 rounded-full border ${
        isGm
          ? 'bg-hl-gold-bg text-hl-gold border-hl-gold-border'
          : 'bg-hl-surface text-hl-subtle border-hl-border'
      }`}
    >
      {role}
    </span>
  )
}

export function PlayersPanel({ gameId, participants, topOffset = 44 }: PlayersPanelProps) {
  const nodeRef = useRef<HTMLDivElement>(null)
  const [state, setState] = useState<PanelState>(() => loadState(gameId))
  const [bounds, setBounds] = useState({ left: 0, top: topOffset, right: 9999, bottom: 9999 })

  const updateBounds = useCallback(() => {
    const w = nodeRef.current?.offsetWidth ?? 200
    const h = nodeRef.current?.offsetHeight ?? 40
    setBounds({
      left: 0,
      top: topOffset,
      right: Math.max(0, window.innerWidth - w),
      bottom: Math.max(0, window.innerHeight - h),
    })
  }, [topOffset])

  // measure after mount and on window resize
  useEffect(() => {
    updateBounds()
    window.addEventListener('resize', updateBounds)
    return () => window.removeEventListener('resize', updateBounds)
  }, [updateBounds])

  // re-measure after collapse/expand (DOM size changes)
  useEffect(() => {
    const id = setTimeout(updateBounds, 0)
    return () => clearTimeout(id)
  }, [state.collapsed, updateBounds])

  useEffect(() => {
    saveState(gameId, state)
  }, [gameId, state])

  function handleDragStop(_e: DraggableEvent, data: DraggableData) {
    setState(s => ({ ...s, x: data.x, y: data.y }))
  }

  function toggleCollapsed() {
    setState(s => ({ ...s, collapsed: !s.collapsed }))
  }

  return (
    <Draggable
      nodeRef={nodeRef}
      handle=".panel-drag-handle"
      position={{ x: state.x, y: state.y }}
      onStop={handleDragStop}
      bounds={bounds}
    >
      <div
        ref={nodeRef}
        style={{ position: 'fixed', top: 0, left: 0, width: state.collapsed ? 'auto' : '200px', zIndex: 50 }}
        className="bg-hl-surface border border-hl-border-mid rounded-[6px] shadow-[0_4px_20px_rgba(0,0,0,0.6)]"
      >
        {/* Title bar — drag handle */}
        <div className="panel-drag-handle bg-hl-inset border-b border-hl-border rounded-t-[6px] px-2 py-1.5 flex items-center justify-between cursor-move select-none">
          <div className="flex items-center gap-1.5">
            <span className="text-hl-border-mid text-[10px] tracking-widest">⠿</span>
            <span className="text-hl-muted text-[8px] tracking-[1px] uppercase">Players</span>
            {state.collapsed && (
              <span className="bg-hl-border text-hl-text-2 text-[8px] px-1.5 rounded-full min-w-[16px] text-center">
                {participants.length}
              </span>
            )}
          </div>
          <button
            onClick={toggleCollapsed}
            className="text-hl-icon text-[11px] leading-none hover:text-hl-muted transition-colors ml-2 cursor-pointer"
          >
            {state.collapsed ? '›' : '‹'}
          </button>
        </div>

        {/* Body — hidden when collapsed */}
        {!state.collapsed && (
          <div className="px-2 py-2 flex flex-col gap-1">
            {participants.map(p => (
              <div key={p.userId} className="flex items-center justify-between gap-1">
                <span className="text-hl-text text-[9px] truncate">{p.displayName}</span>
                <RoleBadge role={p.role} />
              </div>
            ))}
          </div>
        )}
      </div>
    </Draggable>
  )
}
