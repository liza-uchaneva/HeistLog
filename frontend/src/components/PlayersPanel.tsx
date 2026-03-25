// frontend/src/components/PlayersPanel.tsx
import { useRef, useState, useEffect } from 'react'
import Draggable from 'react-draggable'
import type { DraggableData, DraggableEvent } from 'react-draggable'
import type { ParticipantDto } from '../services/api'

interface PlayersPanelProps {
  gameId: string
  participants: ParticipantDto[]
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
          ? 'bg-[#2a2218] text-[#c8a96e] border-[#3a3020]'
          : 'bg-[#1a1a24] text-[#8888a0] border-[#2a2a35]'
      }`}
    >
      {role}
    </span>
  )
}

export function PlayersPanel({ gameId, participants }: PlayersPanelProps) {
  const nodeRef = useRef<HTMLDivElement>(null)
  const [state, setState] = useState<PanelState>(() => loadState(gameId))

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
      bounds="window"
    >
      <div
        ref={nodeRef}
        style={{ position: 'fixed', width: state.collapsed ? 'auto' : '200px', zIndex: 50 }}
        className="bg-[#1a1a24] border border-[#3a3a4a] rounded-[6px] shadow-[0_4px_20px_rgba(0,0,0,0.6)]"
      >
        {/* Title bar — drag handle */}
        <div className="panel-drag-handle bg-[#13131c] border-b border-[#2a2a35] rounded-t-[6px] px-2 py-1.5 flex items-center justify-between cursor-move select-none">
          <div className="flex items-center gap-1.5">
            <span className="text-[#3a3a4a] text-[10px] tracking-widest">⠿</span>
            <span className="text-[#6b6b7a] text-[8px] tracking-[1px] uppercase">Players</span>
            {state.collapsed && (
              <span className="bg-[#2a2a35] text-[#a0a0b8] text-[8px] px-1.5 rounded-full min-w-[16px] text-center">
                {participants.length}
              </span>
            )}
          </div>
          <button
            onClick={toggleCollapsed}
            className="text-[#4a4a5a] text-[11px] leading-none hover:text-[#6b6b7a] transition-colors ml-2 cursor-pointer"
          >
            {state.collapsed ? '›' : '‹'}
          </button>
        </div>

        {/* Body — hidden when collapsed */}
        {!state.collapsed && (
          <div className="px-2 py-2 flex flex-col gap-1">
            {participants.map(p => (
              <div key={p.userId} className="flex items-center justify-between gap-1">
                <span className="text-[#e8e8f0] text-[9px] truncate">{p.displayName}</span>
                <RoleBadge role={p.role} />
              </div>
            ))}
          </div>
        )}
      </div>
    </Draggable>
  )
}
