// frontend/src/components/factions/FactionMap.tsx
// The relationships map: factions and the crew as nodes, statuses as directed, coloured edges.
// Layout: d3-force. Nodes the GM has placed are pinned at their saved position; the rest are
// laid out around them. The GM drags nodes (saved on drop); everyone pans and zooms.
import { useEffect, useMemo, useRef, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import {
  forceCollide, forceLink, forceManyBody, forceSimulation,
  type Simulation, type SimulationLinkDatum, type SimulationNodeDatum,
} from 'd3-force'
import { factionKeys, factionsApi } from '../../services/factions'
import type { FactionGraphDto } from '../../services/factions'
import { formatStatus, statusColorVar } from './status'

interface MapNode extends SimulationNodeDatum {
  id: string
  name: string
  imageUrl: string | null
  isCrew: boolean
  isHidden: boolean
}

interface MapLink extends SimulationLinkDatum<MapNode> {
  from: string
  to: string
  value: number
}

const HEIGHT = 520
const FACTION_R = 22
const CREW_R = 28
const DRAG_THRESHOLD = 4
const MIN_ZOOM = 0.3
const MAX_ZOOM = 3

const radius = (n: MapNode) => (n.isCrew ? CREW_R : FACTION_R)
const edgeWidth = (v: number) => [0, 1.5, 3, 4.5][Math.min(3, Math.abs(v))]
const arrowId = (v: number) => (v < 0 ? 'hl-arrow-neg' : 'hl-arrow-pos')
const shortName = (s: string) => (s.length > 18 ? `${s.slice(0, 17)}…` : s)

// Build simulation nodes/links from the server graph. Saved positions are pinned; unplaced
// nodes start where they were last time (by id) so a refetch doesn't scramble the map.
function buildModel(graph: FactionGraphDto, lastPositions: Map<string, { x: number; y: number }>) {
  const nodes: MapNode[] = graph.nodes.map(n => {
    const placed = n.x != null && n.y != null
    const last = lastPositions.get(n.id)
    return {
      id: n.id,
      name: n.name,
      imageUrl: n.imageUrl,
      isCrew: n.isCrew,
      isHidden: n.isHidden,
      x: placed ? n.x! : last?.x,
      y: placed ? n.y! : last?.y,
      fx: placed ? n.x : null,
      fy: placed ? n.y : null,
    }
  })
  const links: MapLink[] = graph.edges.map(e => ({ source: e.from, target: e.to, from: e.from, to: e.to, value: e.value }))
  return { nodes, links }
}

export function FactionMap({ gameId, isGm }: { gameId: string; isGm: boolean }) {
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const { data: graph } = useQuery({
    queryKey: factionKeys.graph(gameId),
    queryFn: () => factionsApi.getGraph(gameId),
  })

  // Last known positions of every node, so rebuilding after a refetch keeps the layout.
  const [lastPositions] = useState(() => new Map<string, { x: number; y: number }>())
  const model = useMemo(() => (graph ? buildModel(graph, lastPositions) : null), [graph, lastPositions])

  // Re-render on every simulation tick (d3 mutates the node objects in place).
  const [, setTick] = useState(0)
  const simRef = useRef<Simulation<MapNode, MapLink> | null>(null)

  useEffect(() => {
    if (!model) return
    const sim = forceSimulation<MapNode, MapLink>(model.nodes)
      .force('link', forceLink<MapNode, MapLink>(model.links).id(d => d.id).distance(140))
      .force('charge', forceManyBody().strength(-400))
      .force('collide', forceCollide<MapNode>().radius(d => radius(d) + 18))
      .on('tick', () => {
        for (const n of model.nodes) lastPositions.set(n.id, { x: n.x ?? 0, y: n.y ?? 0 })
        setTick(t => t + 1)
      })
    simRef.current = sim
    return () => { sim.stop() }
  }, [model, lastPositions])

  // ── viewport: pan + zoom ───────────────────────────────────────────────────
  const svgRef = useRef<SVGSVGElement>(null)
  const [width, setWidth] = useState(600)
  const [view, setView] = useState<{ k: number; tx: number; ty: number } | null>(null)

  useEffect(() => {
    const svg = svgRef.current
    if (!svg) return
    const ro = new ResizeObserver(entries => setWidth(entries[0].contentRect.width))
    ro.observe(svg)
    return () => ro.disconnect()
  }, [])

  // Graph origin starts in the middle of the canvas.
  const v = view ?? { k: 1, tx: width / 2, ty: HEIGHT / 2 }

  // Wheel zoom around the cursor. A native listener so preventDefault works (React's is passive).
  useEffect(() => {
    const svg = svgRef.current
    if (!svg) return
    const onWheel = (e: WheelEvent) => {
      e.preventDefault()
      const rect = svg.getBoundingClientRect()
      const px = e.clientX - rect.left
      const py = e.clientY - rect.top
      setView(prev => {
        const cur = prev ?? { k: 1, tx: rect.width / 2, ty: HEIGHT / 2 }
        const k = Math.min(MAX_ZOOM, Math.max(MIN_ZOOM, cur.k * Math.exp(-e.deltaY * 0.0015)))
        return { k, tx: px - ((px - cur.tx) * k) / cur.k, ty: py - ((py - cur.ty) * k) / cur.k }
      })
    }
    svg.addEventListener('wheel', onWheel, { passive: false })
    return () => svg.removeEventListener('wheel', onWheel)
  }, [])

  // ── pointer: pan the background, drag (GM) or click a node ────────────────
  const gesture = useRef<
    | { kind: 'pan'; startX: number; startY: number; tx: number; ty: number }
    | { kind: 'node'; node: MapNode; startX: number; startY: number; moved: boolean }
    | null
  >(null)

  function toGraph(clientX: number, clientY: number) {
    const rect = svgRef.current!.getBoundingClientRect()
    return { x: (clientX - rect.left - v.tx) / v.k, y: (clientY - rect.top - v.ty) / v.k }
  }

  function onBackgroundDown(e: React.PointerEvent) {
    svgRef.current?.setPointerCapture(e.pointerId)
    gesture.current = { kind: 'pan', startX: e.clientX, startY: e.clientY, tx: v.tx, ty: v.ty }
  }

  function onNodeDown(e: React.PointerEvent, node: MapNode) {
    e.stopPropagation()
    svgRef.current?.setPointerCapture(e.pointerId)
    gesture.current = { kind: 'node', node, startX: e.clientX, startY: e.clientY, moved: false }
  }

  function onPointerMove(e: React.PointerEvent) {
    const g = gesture.current
    if (!g) return
    if (g.kind === 'pan') {
      setView({ k: v.k, tx: g.tx + e.clientX - g.startX, ty: g.ty + e.clientY - g.startY })
      return
    }
    if (!isGm) return
    if (!g.moved && Math.hypot(e.clientX - g.startX, e.clientY - g.startY) < DRAG_THRESHOLD) return
    g.moved = true
    const p = toGraph(e.clientX, e.clientY)
    g.node.fx = p.x
    g.node.fy = p.y
    simRef.current?.alphaTarget(0.3).restart()
  }

  async function onPointerUp() {
    const g = gesture.current
    gesture.current = null
    if (!g || g.kind !== 'node') return
    if (!g.moved) {
      navigate(g.node.isCrew ? `/game/${gameId}/crew` : `/game/${gameId}/factions/${g.node.id}`)
      return
    }
    simRef.current?.alphaTarget(0)
    try {
      await factionsApi.setMapPosition(gameId, g.node.id, g.node.fx!, g.node.fy!)
    } finally {
      queryClient.invalidateQueries({ queryKey: factionKeys.graph(gameId) })
    }
  }

  // ── render ────────────────────────────────────────────────────────────────
  const nodes = model?.nodes ?? []
  const links = model?.links ?? []
  const pairs = new Set(links.map(l => `${l.from}|${l.to}`))
  const onlyCrew = nodes.length === 1

  return (
    <div className="relative">
      <svg
        ref={svgRef}
        width="100%"
        height={HEIGHT}
        className="block bg-hl-inset border border-hl-border rounded touch-none select-none cursor-grab"
        onPointerDown={onBackgroundDown}
        onPointerMove={onPointerMove}
        onPointerUp={onPointerUp}
        onPointerCancel={() => { gesture.current = null }}
      >
        <defs>
          {(['hl-arrow-neg', 'hl-arrow-pos'] as const).map(id => (
            <marker key={id} id={id} viewBox="0 0 10 10" refX="9" refY="5" markerWidth="9" markerHeight="9"
              markerUnits="userSpaceOnUse" orient="auto-start-reverse">
              <path d="M0,0 L10,5 L0,10 z" style={{ fill: id === 'hl-arrow-neg' ? 'var(--hl-red)' : 'var(--hl-green)' }} />
            </marker>
          ))}
          {nodes.filter(n => n.imageUrl).map(n => (
            <clipPath key={n.id} id={`hl-clip-${n.id}`}>
              <circle r={radius(n) - 2} />
            </clipPath>
          ))}
        </defs>

        <g transform={`translate(${v.tx},${v.ty}) scale(${v.k})`}>
          {/* Edges */}
          {links.map(l => {
            const s = l.source as MapNode
            const t = l.target as MapNode
            if (s.x == null || t.x == null || s.y == null || t.y == null) return null
            const dx = t.x - s.x
            const dy = t.y - s.y
            const len = Math.hypot(dx, dy) || 1
            // Both directions present → bend each to its own side so both show.
            const bend = pairs.has(`${l.to}|${l.from}`) ? 30 : 0
            const cx = (s.x + t.x) / 2 - (dy / len) * bend
            const cy = (s.y + t.y) / 2 + (dx / len) * bend
            // Stop the line at the target's edge so the arrowhead is visible.
            const ex = t.x - cx
            const ey = t.y - cy
            const el = Math.hypot(ex, ey) || 1
            const endX = t.x - (ex / el) * (radius(t) + 3)
            const endY = t.y - (ey / el) * (radius(t) + 3)
            return (
              <path
                key={`${l.from}|${l.to}`}
                d={`M${s.x},${s.y} Q${cx},${cy} ${endX},${endY}`}
                fill="none"
                style={{ stroke: statusColorVar(l.value), strokeWidth: edgeWidth(l.value), opacity: 0.85 }}
                markerEnd={`url(#${arrowId(l.value)})`}
              >
                <title>{`${s.name} → ${t.name}: ${formatStatus(l.value)}`}</title>
              </path>
            )
          })}

          {/* Nodes */}
          {nodes.map(n => {
            if (n.x == null || n.y == null) return null
            const r = radius(n)
            return (
              <g
                key={n.id}
                transform={`translate(${n.x},${n.y})`}
                onPointerDown={e => onNodeDown(e, n)}
                className={isGm ? 'cursor-move' : 'cursor-pointer'}
                style={{ opacity: n.isHidden ? 0.5 : 1 }}
              >
                <title>{n.isCrew ? 'Crew' : n.isHidden ? `${n.name} (hidden)` : n.name}</title>
                <circle
                  r={r}
                  style={{
                    fill: n.isCrew ? 'var(--hl-gold-bg)' : 'var(--hl-surface)',
                    stroke: n.isCrew ? 'var(--hl-gold)' : 'var(--hl-border-mid)',
                    strokeWidth: n.isCrew ? 2.5 : 1.5,
                    strokeDasharray: n.isHidden ? '4 3' : undefined,
                  }}
                />
                {n.imageUrl ? (
                  <image
                    href={n.imageUrl}
                    x={-(r - 2)} y={-(r - 2)} width={(r - 2) * 2} height={(r - 2) * 2}
                    preserveAspectRatio="xMidYMin slice"
                    clipPath={`url(#hl-clip-${n.id})`}
                  />
                ) : (
                  <text textAnchor="middle" dominantBaseline="central" fontSize={n.isCrew ? 13 : 14}
                    style={{ fill: n.isCrew ? 'var(--hl-gold)' : 'var(--hl-text-2)' }}>
                    {n.isCrew ? 'Crew' : n.name.charAt(0).toUpperCase()}
                  </text>
                )}
                {!n.isCrew && (
                  <text y={r + 13} textAnchor="middle" fontSize={10} style={{ fill: 'var(--hl-text-2)' }}>
                    {shortName(n.name)}
                  </text>
                )}
              </g>
            )
          })}
        </g>
      </svg>
      {onlyCrew && (
        <div className="absolute inset-x-0 bottom-3 text-center text-hl-border-mid text-[10px]">No factions yet.</div>
      )}
      {!onlyCrew && (
        <div className="mt-1 text-hl-muted text-[9px]">
          {isGm ? 'Drag factions to arrange the map; everyone sees your layout. Scroll to zoom.' : 'Scroll to zoom, drag the background to move around.'}
        </div>
      )}
    </div>
  )
}
