// frontend/src/pages/GamePage.tsx
import { useState } from 'react'
import { useParams, Link, useNavigate } from 'react-router-dom'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { useAuth } from '../hooks/useAuth'
import { useSignalR } from '../hooks/useSignalR'
import { api } from '../services/api'
import type { GameDetailDto, PersonDto, PlaceDto } from '../services/api'
import { PlayersPanel } from '../components/PlayersPanel'
import { ClockList } from '../components/ClockList'
import { EntityList } from '../components/EntityList'
import { GameSettingsModal } from '../components/GameSettingsModal'

type Tab = 'clocks' | 'people' | 'places'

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

export function GamePage() {
  const { id } = useParams<{ id: string }>()
  const { user, logout } = useAuth()
  const [activeTab, setActiveTab] = useState<Tab>('clocks')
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

  const { data: people = [] } = useQuery({
    queryKey: ['people', id],
    queryFn: () => api.getPeople(id!),
    enabled: !!id && !!game && activeTab === 'people',
    staleTime: 30_000,
  })

  const { data: places = [] } = useQuery({
    queryKey: ['places', id],
    queryFn: () => api.getPlaces(id!),
    enabled: !!id && !!game && activeTab === 'places',
    staleTime: 30_000,
  })

  const isGm = game?.myRole === 'GM'
  const gmUserId = game?.participants.find(p => p.role === 'GM')?.userId ?? ''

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

      {/* Body */}
      <div className="p-3 max-w-lg mx-auto flex flex-col gap-2.5">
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
          <>
            {/* Tab bar */}
            <div className="flex gap-1">
              {(['clocks', 'people', 'places'] as Tab[]).map(tab => (
                <button
                  key={tab}
                  onClick={() => setActiveTab(tab)}
                  className={`px-3 py-1 rounded-full text-[10px] transition-colors cursor-pointer capitalize ${
                    activeTab === tab
                      ? 'bg-hl-gold-bg text-hl-gold border border-hl-gold-border'
                      : 'text-hl-muted hover:text-hl-text-2'
                  }`}
                >
                  {tab}
                </button>
              ))}
            </div>

            {/* Tab content */}
            {activeTab === 'clocks' && (
              <ClockList
                gameId={id!}
                clocks={game.clocks}
                isGm={isGm}
              />
            )}

            {activeTab === 'people' && (
              <EntityList
                gameId={id!}
                entityType="person"
                entities={people}
                isGm={isGm}
                currentUserId={user?.id ?? ''}
                gmUserId={gmUserId}
                availableClocks={game.clocks}
                onEntitiesChanged={(updated) =>
                  queryClient.setQueryData<PersonDto[]>(['people', id], updated as PersonDto[])
                }
              />
            )}

            {activeTab === 'places' && (
              <EntityList
                gameId={id!}
                entityType="place"
                entities={places}
                isGm={isGm}
                currentUserId={user?.id ?? ''}
                gmUserId={gmUserId}
                availableClocks={game.clocks}
                onEntitiesChanged={(updated) =>
                  queryClient.setQueryData<PlaceDto[]>(['places', id], updated as PlaceDto[])
                }
              />
            )}
          </>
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
