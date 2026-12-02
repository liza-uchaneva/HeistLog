// frontend/src/pages/GamePage.tsx
import { useState } from 'react'
import { useParams, Link, useNavigate } from 'react-router-dom'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { useAuth } from '../hooks/useAuth'
import { useSignalR } from '../hooks/useSignalR'
import { api } from '../services/api'
import { factionKeys } from '../services/factions'
import type { GameDetailDto, PersonDto, PlaceDto } from '../services/api'
import { PlayersPanel } from '../components/PlayersPanel'
import { GameSettingsModal } from '../components/GameSettingsModal'
import { GameNav } from '../components/game/GameNav'
import { GameSection } from '../components/game/GameSection'
import { FactionPage } from './FactionPage'
import { CrewPage } from './CrewPage'
import { CharactersPage } from './CharactersPage'
import { SheetPage } from './SheetPage'
import { sheetsApi } from '../services/sheets'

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

export function GamePage({ section = 'game' }: { section?: 'game' | 'crew' | 'characters' | 'sheet' | 'faction' }) {
  const { id, sheetId } = useParams<{ id: string; sheetId?: string }>()
  const { user, logout } = useAuth()
  const navigate = useNavigate()
  const [showSettings, setShowSettings] = useState(false)

  const queryClient = useQueryClient()

  const { data: game, isLoading, isError, error } = useQuery({
    queryKey: ['game', id],
    queryFn: () => api.getGame(id!),
    enabled: !!id,
    retry: false,
    staleTime: 30_000,
  })

  const isGm = game?.myRole === 'GM'
  const gmUserId = game?.participants.find(p => p.role === 'GM')?.userId ?? ''

  // On a sheet page, highlight the nav item the sheet belongs to (same query/cache as SheetPage).
  const { data: openSheet } = useQuery({
    queryKey: ['sheet', id, sheetId],
    queryFn: () => sheetsApi.getSheet(id!, sheetId!),
    enabled: section === 'sheet' && !!id && !!sheetId,
  })
  const sheetSection = section === 'sheet' ? (openSheet?.ownerType === 'crew' ? 'crew' : 'characters') : undefined

  useSignalR(id!, {
    onClockAdded: (clock) => {
      queryClient.setQueryData<GameDetailDto>(['game', id], (old) =>
        old ? { ...old, clocks: [...old.clocks, clock] } : old
      )
    },
    onClockUpdated: (clock) => {
      queryClient.setQueryData<GameDetailDto>(['game', id], (old) =>
        old
          ? { ...old, clocks: old.clocks.map((c) => (c.id === clock.id ? clock : c)) }
          : old
      )
      const patchLinkedClock = <T extends { linkedClocks: { id: string; name: string; currentValue: number; segmentCount: number; isTemporary: boolean }[] }>(items: T[]): T[] =>
        items.map(item => ({
          ...item,
          linkedClocks: item.linkedClocks.map(lc =>
            lc.id === clock.id
              ? { id: clock.id, name: clock.name, currentValue: clock.currentValue, segmentCount: clock.segmentCount, isTemporary: clock.isTemporary }
              : lc
          ),
        }))
      queryClient.setQueryData<PersonDto[]>(['people', id], (old = []) => patchLinkedClock(old))
      queryClient.setQueryData<PlaceDto[]>(['places', id], (old = []) => patchLinkedClock(old))
    },
    onClockRemoved: (clockId) => {
      queryClient.setQueryData<GameDetailDto>(['game', id], (old) =>
        old ? { ...old, clocks: old.clocks.filter((c) => c.id !== clockId) } : old
      )
      queryClient.setQueryData<PersonDto[]>(['people', id], (old = []) =>
        old.map(p => ({ ...p, linkedClocks: p.linkedClocks.filter(lc => lc.id !== clockId) }))
      )
      queryClient.setQueryData<PlaceDto[]>(['places', id], (old = []) =>
        old.map(p => ({ ...p, linkedClocks: p.linkedClocks.filter(lc => lc.id !== clockId) }))
      )
    },

    onPersonAdded: (person) => {
      queryClient.setQueryData<PersonDto[]>(['people', id], (old = []) =>
        old.some(p => p.id === person.id) ? old : [...old, person]
      )
    },
    onPersonUpdated: (person) => {
      queryClient.setQueryData<PersonDto[]>(['people', id], (old = []) =>
        old.map(p => p.id === person.id ? person : p)
      )
    },
    onPersonRemoved: (personId) => {
      queryClient.setQueryData<PersonDto[]>(['people', id], (old = []) =>
        old.filter(p => p.id !== personId)
      )
    },
    onPersonNoteAdded: (entityId, note) => {
      queryClient.setQueryData<PersonDto[]>(['people', id], (old = []) =>
        old.map(p =>
          p.id === entityId
            ? { ...p, notes: p.notes.some(n => n.id === note.id) ? p.notes : [...p.notes, note] }
            : p
        )
      )
    },
    onPersonNoteRemoved: (entityId, noteId) => {
      queryClient.setQueryData<PersonDto[]>(['people', id], (old = []) =>
        old.map(p =>
          p.id === entityId ? { ...p, notes: p.notes.filter(n => n.id !== noteId) } : p
        )
      )
    },

    onPlaceAdded: (place) => {
      queryClient.setQueryData<PlaceDto[]>(['places', id], (old = []) =>
        old.some(p => p.id === place.id) ? old : [...old, place]
      )
    },
    onPlaceUpdated: (place) => {
      queryClient.setQueryData<PlaceDto[]>(['places', id], (old = []) =>
        old.map(p => p.id === place.id ? place : p)
      )
    },
    onPlaceRemoved: (placeId) => {
      queryClient.setQueryData<PlaceDto[]>(['places', id], (old = []) =>
        old.filter(p => p.id !== placeId)
      )
    },
    onPlaceNoteAdded: (entityId, note) => {
      queryClient.setQueryData<PlaceDto[]>(['places', id], (old = []) =>
        old.map(p =>
          p.id === entityId
            ? { ...p, notes: p.notes.some(n => n.id === note.id) ? p.notes : [...p.notes, note] }
            : p
        )
      )
    },
    onPlaceNoteRemoved: (entityId, noteId) => {
      queryClient.setQueryData<PlaceDto[]>(['places', id], (old = []) =>
        old.map(p =>
          p.id === entityId ? { ...p, notes: p.notes.filter(n => n.id !== noteId) } : p
        )
      )
    },
    onGameDeleted: () => {
      navigate('/game-ended?reason=deleted')
    },
    onPlayerRemoved: (removedUserId) => {
      if (removedUserId === user?.id) {
        navigate('/game-ended?reason=removed')
      } else {
        queryClient.setQueryData<GameDetailDto>(['game', id], (old) =>
          old
            ? { ...old, participants: old.participants.filter(p => p.userId !== removedUserId) }
            : old
        )
      }
    },
    onGameUpdated: (updated) => {
      queryClient.setQueryData<GameDetailDto>(['game', id], updated)
    },
    // Faction events carry no payload: refetch the lists, pages and map that show factions,
    // and people (their faction badges).
    onFactionsChanged: () => {
      for (const key of [
        factionKeys.list(id!),
        factionKeys.detailRoot(id!),
        factionKeys.graph(id!),
        factionKeys.template(id!),
        ['people', id],
        ['sheet', id], // a new faction template changes faction sheets

      ]) {
        queryClient.invalidateQueries({ queryKey: key })
      }
    },
  })

  const isNotFound = isError && error instanceof Error && error.message.startsWith('404')

  return (
    <div className="min-h-screen bg-hl-bg">
      {/* Top bar */}
      <div className="bg-hl-inset border-b border-hl-border px-4 py-2.5 flex justify-between items-center">
        <div className="flex items-center gap-2.5 text-[11px]">
          {game && (
            <>
              <span className="text-hl-text text-[12px] font-semibold">{game.name}</span>
              <button
                onClick={() => setShowSettings(true)}
                className="text-hl-icon hover:text-hl-text-2 text-[18px] leading-none cursor-pointer transition-colors"
                title="Game settings"
              >
                ⚙
              </button>
              <RoleBadge role={game.myRole} />
            </>
          )}
        </div>
        <div className="flex items-center gap-3 text-[11px]">
          <Link to="/dashboard" className="text-hl-muted hover:text-hl-text-2 transition-colors cursor-pointer">
            {user?.displayName}
          </Link>
          <button
            onClick={logout}
            className="text-hl-gold hover:text-hl-gold-light transition-colors cursor-pointer"
          >
            Sign out
          </button>
        </div>
      </div>

      {/* Body — a uniform width across all sections (wide enough for the crew turf grid) */}
      <div className="p-3 max-w-5xl mx-auto flex flex-col gap-2.5">
        {isLoading && (
          <div className="text-hl-muted text-xs p-4">Loading...</div>
        )}

        {isNotFound && (
          <div className="text-hl-muted text-xs p-4">Game not found.</div>
        )}

        {isError && !isNotFound && (
          <div className="text-hl-muted text-xs p-4">Something went wrong.</div>
        )}

        {game && (
          <div className="flex flex-col gap-3 md:flex-row">
            <GameNav gameId={id!} sheetSection={sheetSection} gameActive={section === 'faction'} />
            <div className="min-w-0 flex-1 flex flex-col gap-2.5">
              {section === 'game' && (
                <GameSection
                  game={game}
                  gameId={id!}
                  isGm={isGm}
                  currentUserId={user?.id ?? ''}
                  gmUserId={gmUserId}
                />
              )}
              {section === 'crew' && <CrewPage />}
              {section === 'characters' && <CharactersPage />}
              {section === 'sheet' && <SheetPage />}
              {section === 'faction' && <FactionPage />}
            </div>
          </div>
        )}
      </div>

      {game && <PlayersPanel gameId={id!} participants={game.participants} />}

      {showSettings && game && user && (
        <GameSettingsModal
          game={game}
          isGm={isGm}
          currentUserId={user?.id ?? ''}
          onClose={() => setShowSettings(false)}
          onGameDeleted={() => navigate('/game-ended?reason=deleted')}
          onGameLeft={() => navigate('/dashboard')}
          onPlayerRemoved={(removedUserId) => {
            queryClient.setQueryData<GameDetailDto>(['game', id], (old) =>
              old
                ? { ...old, participants: old.participants.filter(p => p.userId !== removedUserId) }
                : old
            )
            setShowSettings(false)
          }}
          onGameUpdated={(updated) => {
            queryClient.setQueryData<GameDetailDto>(['game', id], updated)
            setShowSettings(false)
          }}
        />
      )}
    </div>
  )
}
