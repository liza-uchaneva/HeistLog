// frontend/src/components/factions/FactionMap.tsx
// The relationships map: the crew, factions (circles) and people (squares, with a corner icon for
// their faction) as nodes; GM-written links as coloured, labelled curves (several per pair fan
// out), and the crew's status with each faction as red/green edges. People appear when they have
// a link the viewer can see, or when the GM added them with "+ Add person".
// Layout: d3-force. Nodes the GM has placed are pinned at their saved position; the rest are
// laid out around them. The GM drags nodes (saved on drop); everyone pans and zooms.
import { useEffect, useMemo, useRef, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import {
  forceCollide, forceLink, forceManyBody, forceSimulation,
  type Simulation, type SimulationLinkDatum, type SimulationNodeDatum,
} from 'd3-force'
import { factionKeys, factionsApi, type FactionBadge } from '../../services/factions'
import { api } from '../../services/api'
import type { FactionGraphDto, FactionGraphEdgeDto } from '../../services/factions'
import { formatStatus, statusColorVar } from './status'
import { LINK_COLORS, linkColorVar } from '../links/linkColors'

interface MapNode extends SimulationNodeDatum {
  id: string
  name: string
  imageUrl: string | null
  kind: 'crew' | 'faction' | 'person'
  isHidden: boolean
  isOnMap: boolean
  badges: FactionBadge[]
}

// One force link per connected pair, however many edges it has, so a pair with five links
// isn't pulled five times as hard.
type MapLink = SimulationLinkDatum<MapNode>

// An edge to draw, with its sideways bend (0 = straight). The bend is measured along the
// perpendicular of the pair's canonical direction (lower id → higher id), so A→B and B→A
// in the same pair fan apart instead of mirroring onto each other.
interface MapEdge extends FactionGraphEdgeDto {
  bend: number
  canonFrom: string
  canonTo: string
}

const HEIGHT = 520
const FACTION_R = 22
const CREW_R = 28
const PERSON_SIZE = 44
const BADGE_R = 9
const DRAG_THRESHOLD = 4
const MIN_ZOOM = 0.3
const MAX_ZOOM = 3

// For collisions and for trimming edges at the node's rim (a square counts as its half-side + 2).
const radius = (n: MapNode) => (n.kind === 'crew' ? CREW_R : n.kind === 'person' ? PERSON_SIZE / 2 + 2 : FACTION_R)
const edgeWidth = (v: number) => [0, 1.5, 3, 4.5][Math.min(3, Math.abs(v))]
const arrowId = (v: number) => (v < 0 ? 'hl-arrow-neg' : 'hl-arrow-pos')
const shortName = (s: string) => (s.length > 18 ? `${s.slice(0, 17)}…` : s)
const shortLabel = (s: string) => (s.length > 24 ? `${s.slice(0, 23)}…` : s)
const FAN_STEP = 34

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
      kind: n.kind,
      isHidden: n.isHidden,
      isOnMap: n.isOnMap,
      badges: n.badges,
      x: placed ? n.x! : last?.x,
      y: placed ? n.y! : last?.y,
      fx: placed ? n.x : null,
      fy: placed ? n.y : null,
    }
  })
  // Group edges by unordered pair; within a group, crew first then by id, so the fan is stable.
  const groups = new Map<string, FactionGraphEdgeDto[]>()
  for (const e of graph.edges) {
    const key = [e.from, e.to].sort().join('|')
    groups.set(key, [...(groups.get(key) ?? []), e])
  }
  const links: MapLink[] = []
  const edges: MapEdge[] = []
  for (const [key, group] of groups) {
    const [canonFrom, canonTo] = key.split('|')
    links.push({ source: canonFrom, target: canonTo })
    group.sort((a, b) => (a.kind === b.kind ? a.id.localeCompare(b.id) : a.kind === 'crew' ? -1 : 1))
    group.forEach((e, i) => edges.push({ ...e, bend: (i - (group.length - 1) / 2) * FAN_STEP, canonFrom, canonTo }))
  }
  const byId = new Map(nodes.map(n => [n.id, n]))
  return { nodes, links, edges, byId }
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
    // When the GM's layout settles, save every node that has no saved position yet, so players
    // see the GM's arrangement instead of laying it out themselves. Saving refetches the graph,
    // and then every node is placed, so this runs at most once per new node.
    if (isGm) {
      sim.on('end', () => {
        const unplaced = model.nodes.filter(n => n.fx == null && n.x != null && n.y != null)
        if (unplaced.length === 0) return
        Promise.all(unplaced.map(n => factionsApi.setMapPosition(gameId, n.id, n.x!, n.y!)))
          .catch(() => { /* not fatal: the layout is simply laid out again next time */ })
          .finally(() => queryClient.invalidateQueries({ queryKey: factionKeys.graph(gameId) }))
      })
    }
    simRef.current = sim
    return () => { sim.stop() }
  }, [model, lastPositions, isGm, gameId, queryClient])

  // ── viewport: pan + zoom ───────────────────────────────────────────────────
  const svgRef = useRef<SVGSVGElement>(null)
  const [width, setWidth] = useState(600)
  const [view, setView] = useState<{ k: number; tx: number; ty: number } | null>(null)

  // GM: the small menu on a person's square (Open card / Remove from map), and "+ Add person".
  const [menu, setMenu] = useState<{ personId: string; x: number; y: number } | null>(null)
  const [adding, setAdding] = useState(false)
  const { data: people = [] } = useQuery({
    queryKey: ['people', gameId],
    queryFn: () => api.getPeople(gameId),
    enabled: isGm,
  })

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

  // ── pointer: pan the background, drag (GM) or click a node, pinch to zoom ───
  // The node is kept by id and looked up in the current model, so a refetch mid-drag
  // (which rebuilds the node objects) doesn't strand the drag.
  const pointers = useRef(new Map<number, { x: number; y: number }>())
  const gesture = useRef<
    | { kind: 'pan'; startX: number; startY: number; tx: number; ty: number }
    | { kind: 'node'; nodeId: string; startX: number; startY: number; moved: boolean }
    | { kind: 'pinch'; dist: number; k: number; tx: number; ty: number; cx: number; cy: number }
    | null
  >(null)

  const findNode = (id: string) => model?.nodes.find(n => n.id === id)

  function toGraph(clientX: number, clientY: number) {
    const rect = svgRef.current!.getBoundingClientRect()
    return { x: (clientX - rect.left - v.tx) / v.k, y: (clientY - rect.top - v.ty) / v.k }
  }

  // A second finger turns whatever was happening into a pinch.
  function startPinchIfTwo() {
    if (pointers.current.size !== 2) return false
    const [p1, p2] = [...pointers.current.values()]
    const rect = svgRef.current!.getBoundingClientRect()
    gesture.current = {
      kind: 'pinch',
      dist: Math.hypot(p1.x - p2.x, p1.y - p2.y) || 1,
      k: v.k, tx: v.tx, ty: v.ty,
      cx: (p1.x + p2.x) / 2 - rect.left,
      cy: (p1.y + p2.y) / 2 - rect.top,
    }
    simRef.current?.alphaTarget(0)
    return true
  }

  function onBackgroundDown(e: React.PointerEvent) {
    setMenu(null)
    setAdding(false)
    svgRef.current?.setPointerCapture(e.pointerId)
    pointers.current.set(e.pointerId, { x: e.clientX, y: e.clientY })
    if (startPinchIfTwo()) return
    gesture.current = { kind: 'pan', startX: e.clientX, startY: e.clientY, tx: v.tx, ty: v.ty }
  }

  function onNodeDown(e: React.PointerEvent, node: MapNode) {
    e.stopPropagation()
    if (e.button !== 0) return
    svgRef.current?.setPointerCapture(e.pointerId)
    pointers.current.set(e.pointerId, { x: e.clientX, y: e.clientY })
    if (startPinchIfTwo()) return
    gesture.current = { kind: 'node', nodeId: node.id, startX: e.clientX, startY: e.clientY, moved: false }
  }

  function onPointerMove(e: React.PointerEvent) {
    if (pointers.current.has(e.pointerId)) pointers.current.set(e.pointerId, { x: e.clientX, y: e.clientY })
    const g = gesture.current
    if (!g) return
    if (g.kind === 'pinch') {
      if (pointers.current.size < 2) return
      const [p1, p2] = [...pointers.current.values()]
      const dist = Math.hypot(p1.x - p2.x, p1.y - p2.y) || 1
      const k = Math.min(MAX_ZOOM, Math.max(MIN_ZOOM, g.k * (dist / g.dist)))
      setView({ k, tx: g.cx - ((g.cx - g.tx) * k) / g.k, ty: g.cy - ((g.cy - g.ty) * k) / g.k })
      return
    }
    if (g.kind === 'pan') {
      setView({ k: v.k, tx: g.tx + e.clientX - g.startX, ty: g.ty + e.clientY - g.startY })
      return
    }
    // A press on a node: once it has moved, it's a drag, not a click — for everyone.
    if (!g.moved && Math.hypot(e.clientX - g.startX, e.clientY - g.startY) < DRAG_THRESHOLD) return
    g.moved = true
    if (!isGm) return // players can't move nodes
    const node = findNode(g.nodeId)
    if (!node) return
    const p = toGraph(e.clientX, e.clientY)
    node.fx = p.x
    node.fy = p.y
    simRef.current?.alphaTarget(0.3).restart()
  }

  function endPointer(e: React.PointerEvent) {
    pointers.current.delete(e.pointerId)
    const g = gesture.current
    if (g?.kind === 'pinch') {
      if (pointers.current.size === 0) gesture.current = null
      return null
    }
    gesture.current = null
    simRef.current?.alphaTarget(0)
    return g
  }

  async function onPointerUp(e: React.PointerEvent) {
    const g = endPointer(e)
    if (!g || g.kind !== 'node') return
    if (!g.moved) {
      const node = findNode(g.nodeId)
      if (node?.kind === 'person') {
        if (isGm && node.x != null && node.y != null) {
          setMenu({ personId: node.id, x: v.tx + node.x * v.k, y: v.ty + node.y * v.k })
        } else {
          navigate(personHref(node.id))
        }
        return
      }
      navigate(g.nodeId === 'crew' ? `/game/${gameId}/crew` : `/game/${gameId}/factions/${g.nodeId}`)
      return
    }
    if (!isGm) return
    const node = findNode(g.nodeId)
    if (!node || node.fx == null || node.fy == null) return
    try {
      await factionsApi.setMapPosition(gameId, node.id, node.fx, node.fy)
    } catch {
      // The save failed: the refetch below puts the node back where the server has it.
    } finally {
      queryClient.invalidateQueries({ queryKey: factionKeys.graph(gameId) })
    }
  }

  function personHref(id: string) {
    return `/game/${gameId}?tab=people&person=${id}`
  }

  async function setOnMap(personId: string, onMap: boolean) {
    setMenu(null)
    setAdding(false)
    try {
      await factionsApi.setPersonOnMap(gameId, personId, onMap)
    } finally {
      queryClient.invalidateQueries({ queryKey: factionKeys.graph(gameId) })
    }
  }

  // ── render ────────────────────────────────────────────────────────────────
  const nodes = model?.nodes ?? []
  const edges = model?.edges ?? []
  const nodeIds = new Set(nodes.map(n => n.id))
  const addable = people.filter(p => !nodeIds.has(p.id))
  const menuNode = menu ? nodes.find(n => n.id === menu.personId) : undefined
  const menuHasLinks = !!menuNode && edges.some(e => e.kind === 'link' && (e.from === menuNode.id || e.to === menuNode.id))
  const onlyCrew = nodes.length === 1

  function renderPerson(n: MapNode) {
    const half = PERSON_SIZE / 2
    const badge = n.badges[0]
    const more = n.badges.length - 1
    return (
      <g
        key={n.id}
        transform={`translate(${n.x},${n.y})`}
        onPointerDown={e => onNodeDown(e, n)}
        className={isGm ? 'cursor-move' : 'cursor-pointer'}
        style={{ opacity: n.isHidden ? 0.5 : 1 }}
      >
        <title>
          {`${n.name}${n.isHidden ? ' (hidden)' : ''}${n.badges.length ? ` — ${n.badges.map(b => b.name).join(', ')}` : ''}`}
        </title>
        <rect
          x={-half} y={-half} width={PERSON_SIZE} height={PERSON_SIZE} rx={4}
          style={{
            fill: 'var(--hl-surface)',
            stroke: 'var(--hl-border-mid)',
            strokeWidth: 1.5,
            strokeDasharray: n.isHidden ? '4 3' : undefined,
          }}
        />
        {n.imageUrl ? (
          <image
            href={n.imageUrl}
            x={-half + 2} y={-half + 2} width={PERSON_SIZE - 4} height={PERSON_SIZE - 4}
            preserveAspectRatio="xMidYMin slice"
            clipPath={`url(#hl-clip-${n.id})`}
          />
        ) : (
          <text textAnchor="middle" dominantBaseline="central" fontSize={14} style={{ fill: 'var(--hl-text-2)' }}>
            {n.name.charAt(0).toUpperCase()}
          </text>
        )}
        {badge && (
          <g>
            <circle cx={half} cy={-half} r={BADGE_R}
              style={{ fill: 'var(--hl-surface)', stroke: 'var(--hl-border-mid)', strokeWidth: 1 }} />
            {badge.imageUrl ? (
              <image
                href={badge.imageUrl}
                x={half - BADGE_R + 1} y={-half - BADGE_R + 1} width={(BADGE_R - 1) * 2} height={(BADGE_R - 1) * 2}
                preserveAspectRatio="xMidYMid slice"
                clipPath={`url(#hl-bclip-${n.id})`}
              />
            ) : (
              <text x={half} y={-half} textAnchor="middle" dominantBaseline="central" fontSize={9}
                style={{ fill: 'var(--hl-text-2)' }}>
                {badge.name.charAt(0).toUpperCase()}
              </text>
            )}
            {more > 0 && (
              <g transform={`translate(${half}, ${-half + BADGE_R + 6})`}>
                <rect x={-8} y={-5} width={16} height={10} rx={5}
                  style={{ fill: 'var(--hl-inset)', stroke: 'var(--hl-border-mid)', strokeWidth: 0.75 }} />
                <text textAnchor="middle" dominantBaseline="central" fontSize={7} style={{ fill: 'var(--hl-text-2)' }}>
                  +{more}
                </text>
              </g>
            )}
          </g>
        )}
        <text y={half + 12} textAnchor="middle" fontSize={10} style={{ fill: 'var(--hl-text-2)' }}>
          {shortName(n.name)}
        </text>
      </g>
    )
  }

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
        onPointerCancel={e => { endPointer(e) }}
      >
        <defs>
          {[
            ['hl-arrow-neg', 'var(--hl-red)'],
            ['hl-arrow-pos', 'var(--hl-green)'],
            ...LINK_COLORS.map(c => [`hl-arrow-${c}`, linkColorVar(c)]),
          ].map(([id, fill]) => (
            <marker key={id} id={id} viewBox="0 0 10 10" refX="9" refY="5" markerWidth="9" markerHeight="9"
              markerUnits="userSpaceOnUse" orient="auto-start-reverse">
              <path d="M0,0 L10,5 L0,10 z" style={{ fill }} />
            </marker>
          ))}
          {nodes.filter(n => n.imageUrl).map(n => (
            <clipPath key={n.id} id={`hl-clip-${n.id}`}>
              {n.kind === 'person'
                ? <rect x={-PERSON_SIZE / 2 + 2} y={-PERSON_SIZE / 2 + 2} width={PERSON_SIZE - 4} height={PERSON_SIZE - 4} rx={3} />
                : <circle r={radius(n) - 2} />}
            </clipPath>
          ))}
          {nodes.filter(n => n.kind === 'person' && n.badges[0]?.imageUrl).map(n => (
            <clipPath key={`b-${n.id}`} id={`hl-bclip-${n.id}`}>
              <circle cx={PERSON_SIZE / 2} cy={-PERSON_SIZE / 2} r={BADGE_R - 1} />
            </clipPath>
          ))}
        </defs>

        <g transform={`translate(${v.tx},${v.ty}) scale(${v.k})`}>
          {/* Edges */}
          {edges.map(e => {
            const s = model!.byId.get(e.from)
            const t = model!.byId.get(e.to)
            const cs = model!.byId.get(e.canonFrom)
            const ct = model!.byId.get(e.canonTo)
            if (!s || !t || !cs || !ct || s.x == null || t.x == null || s.y == null || t.y == null) return null
            if (cs.x == null || ct.x == null || cs.y == null || ct.y == null) return null
            // Perpendicular of the canonical direction, shared by every edge in the pair.
            const cdx = ct.x - cs.x
            const cdy = ct.y - cs.y
            const clen = Math.hypot(cdx, cdy) || 1
            const cx = (s.x + t.x) / 2 - (cdy / clen) * e.bend
            const cy = (s.y + t.y) / 2 + (cdx / clen) * e.bend
            // Stop the line at the target's edge so the arrowhead is visible.
            const ex = t.x - cx
            const ey = t.y - cy
            const el = Math.hypot(ex, ey) || 1
            const endX = t.x - (ex / el) * (radius(t) + 3)
            const endY = t.y - (ey / el) * (radius(t) + 3)
            const path = `M${s.x},${s.y} Q${cx},${cy} ${endX},${endY}`

            if (e.kind === 'crew') {
              const v = e.value ?? 0
              return (
                <path
                  key={e.id}
                  d={path}
                  fill="none"
                  style={{ stroke: statusColorVar(v), strokeWidth: edgeWidth(v), opacity: 0.85 }}
                  markerEnd={`url(#${arrowId(v)})`}
                >
                  <title>{`${s.name} → ${t.name}: ${formatStatus(v)}`}</title>
                </path>
              )
            }

            const color = linkColorVar(e.color)
            const label = e.label ?? ''
            // The curve's midpoint (t = 0.5 on the quadratic), where the label sits.
            const mx = 0.25 * s.x + 0.5 * cx + 0.25 * endX
            const my = 0.25 * s.y + 0.5 * cy + 0.25 * endY
            // Run the label along the curve (its tangent at the midpoint is parallel to the chord),
            // flipped so it never reads upside down. The fan then separates labels at any angle.
            let angle = (Math.atan2(endY - s.y, endX - s.x) * 180) / Math.PI
            if (angle > 90) angle -= 180
            else if (angle < -90) angle += 180
            return (
              <g key={e.id}>
                <path
                  d={path}
                  fill="none"
                  strokeDasharray={e.isHidden ? '5 4' : undefined}
                  style={{ stroke: color, strokeWidth: 2, opacity: 0.85 }}
                  markerEnd={e.isMutual ? undefined : `url(#hl-arrow-${e.color ?? 'grey'})`}
                >
                  <title>{`${s.name} ${e.isMutual ? '↔' : '→'} ${t.name}: ${label}${e.isHidden ? ' (hidden)' : ''}`}</title>
                </path>
                <text
                  x={mx}
                  y={my}
                  dy="0.35em"
                  transform={`rotate(${angle} ${mx} ${my})`}
                  textAnchor="middle"
                  paintOrder="stroke"
                  style={{
                    fontSize: 10, fill: color, stroke: 'var(--hl-inset)', strokeWidth: 3,
                    pointerEvents: 'none', fontStyle: e.isHidden ? 'italic' : undefined,
                  }}
                >
                  {shortLabel(label)}
                </text>
              </g>
            )
          })}

          {/* Nodes */}
          {nodes.map(n => {
            if (n.x == null || n.y == null) return null
            if (n.kind === 'person') return renderPerson(n)
            const r = radius(n)
            return (
              <g
                key={n.id}
                transform={`translate(${n.x},${n.y})`}
                onPointerDown={e => onNodeDown(e, n)}
                className={isGm ? 'cursor-move' : 'cursor-pointer'}
                style={{ opacity: n.isHidden ? 0.5 : 1 }}
              >
                <title>{n.kind === 'crew' ? 'Crew' : n.isHidden ? `${n.name} (hidden)` : n.name}</title>
                <circle
                  r={r}
                  style={{
                    fill: n.kind === 'crew' ? 'var(--hl-gold-bg)' : 'var(--hl-surface)',
                    stroke: n.kind === 'crew' ? 'var(--hl-gold)' : 'var(--hl-border-mid)',
                    strokeWidth: n.kind === 'crew' ? 2.5 : 1.5,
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
                  <text textAnchor="middle" dominantBaseline="central" fontSize={n.kind === 'crew' ? 13 : 14}
                    style={{ fill: n.kind === 'crew' ? 'var(--hl-gold)' : 'var(--hl-text-2)' }}>
                    {n.kind === 'crew' ? 'Crew' : n.name.charAt(0).toUpperCase()}
                  </text>
                )}
                {n.kind !== 'crew' && (
                  <text y={r + 13} textAnchor="middle" fontSize={10} style={{ fill: 'var(--hl-text-2)' }}>
                    {shortName(n.name)}
                  </text>
                )}
              </g>
            )
          })}
        </g>
      </svg>

      {isGm && (
        <div className="absolute top-2 right-2 flex flex-col items-end gap-1">
          <button
            type="button"
            onClick={() => { setAdding(a => !a); setMenu(null) }}
            className="bg-hl-surface border border-hl-border text-hl-gold text-[10px] px-2 py-1 rounded hover:border-hl-gold cursor-pointer"
          >
            + Add person
          </button>
          {adding && (
            <div className="bg-hl-surface border border-hl-border rounded p-1 max-h-60 overflow-y-auto flex flex-col min-w-[10rem]">
              {addable.length === 0 && (
                <div className="text-hl-muted text-[10px] px-2 py-1">Everyone is already on the map.</div>
              )}
              {addable.map(p => (
                <button
                  key={p.id}
                  type="button"
                  onClick={() => setOnMap(p.id, true)}
                  className="text-left text-hl-text-2 text-[10px] px-2 py-1 rounded hover:bg-hl-inset hover:text-hl-text cursor-pointer"
                >
                  {p.name}
                  {p.isHiddenFromPlayers && <span className="text-hl-red text-[9px]"> (hidden)</span>}
                </button>
              ))}
            </div>
          )}
        </div>
      )}

      {menu && menuNode && (
        <div
          className="absolute z-10 bg-hl-surface border border-hl-border rounded p-1 flex flex-col min-w-[9rem]"
          style={{ left: menu.x + PERSON_SIZE / 2 + 6, top: menu.y - PERSON_SIZE / 2 }}
        >
          <div className="text-hl-text text-[10px] font-semibold px-2 pt-1 pb-0.5">{menuNode.name}</div>
          <button
            type="button"
            onClick={() => navigate(personHref(menuNode.id))}
            className="text-left text-hl-text-2 text-[10px] px-2 py-1 rounded hover:bg-hl-inset hover:text-hl-text cursor-pointer"
          >
            Open card
          </button>
          {menuNode.isOnMap && (
            <button
              type="button"
              onClick={() => setOnMap(menuNode.id, false)}
              className="text-left text-hl-text-2 text-[10px] px-2 py-1 rounded hover:bg-hl-inset hover:text-red-400 cursor-pointer"
            >
              Remove from map
            </button>
          )}
          {menuHasLinks && (
            <div className="text-hl-muted text-[9px] px-2 pb-1">
              {menuNode.isOnMap ? 'Still shown after removing: has links.' : 'Shown because they have links.'}
            </div>
          )}
        </div>
      )}

      {onlyCrew && (
        <div className="absolute inset-x-0 bottom-3 text-center text-hl-border-mid text-[10px]">No factions yet.</div>
      )}
      {!onlyCrew && (
        <div className="mt-1 text-hl-muted text-[9px]">
          {isGm ? 'Drag factions and people to arrange the map; everyone sees your layout. Click a person for options. Scroll to zoom.' : 'Scroll to zoom, drag the background to move around.'}
        </div>
      )}
    </div>
  )
}
