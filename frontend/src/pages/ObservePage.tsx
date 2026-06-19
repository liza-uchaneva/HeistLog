// frontend/src/pages/ObservePage.tsx
import { useParams, useSearchParams } from 'react-router-dom'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '../services/api'
import type { GameDetailDto } from '../services/api'
import { ClockList } from '../components/ClockList'
import { PlayersPanel } from '../components/PlayersPanel'
import { useSignalR } from '../hooks/useSignalR'

export function ObservePage() {
  const { id } = useParams<{ id: string }>()
  const [searchParams] = useSearchParams()
  const rawToken = searchParams.get('token')
  const token = rawToken ?? ''
  const queryClient = useQueryClient()
  const gameQueryKey = ['game-observe', id, token]

  const { data: game, isLoading, isError, error } = useQuery({
    queryKey: gameQueryKey,
    queryFn: () => api.getGameAsObserver(id!, token),
    enabled: !!id && rawToken !== null,
    retry: false,
    staleTime: 30_000,
  })

  const is403 = isError && error instanceof Error && error.message.startsWith('403')
  const is404 = isError && error instanceof Error && error.message.startsWith('404')

  useSignalR(id ?? '', {
    onClockAdded: (clock) => {
      queryClient.setQueryData<GameDetailDto>(gameQueryKey, (old) =>
        old ? { ...old, clocks: [...old.clocks, clock] } : old
      )
    },
    onClockUpdated: (clock) => {
      queryClient.setQueryData<GameDetailDto>(gameQueryKey, (old) =>
        old
          ? { ...old, clocks: old.clocks.map((c) => (c.id === clock.id ? clock : c)) }
          : old
      )
    },
    onClockRemoved: (clockId) => {
      queryClient.setQueryData<GameDetailDto>(gameQueryKey, (old) =>
        old ? { ...old, clocks: old.clocks.filter((c) => c.id !== clockId) } : old
      )
    },
  }, {
    joinMethod: 'JoinGameAsObserver',
    joinArgs: [id ?? '', token],
  })

  return (
    <div className="min-h-screen bg-hl-bg">
      {/* Top bar */}
      <div className="bg-hl-inset border-b border-hl-border px-4 py-2.5 flex justify-between items-center">
        <div className="flex items-center gap-2.5 text-[11px]">
          {game && (
            <>
              <span className="text-hl-text text-[12px] font-semibold">{game.name}</span>
              <span className="text-[10px] px-1.5 py-0.5 rounded-full border bg-hl-observer-bg text-hl-observer-text border-hl-observer-border">
                Observer
              </span>
            </>
          )}
        </div>
        <div className="text-hl-muted text-[11px]">Read-only view</div>
      </div>

      {/* Body */}
      <div className="p-3 max-w-lg mx-auto flex flex-col gap-2.5">
        {!isLoading && rawToken === null && (
          <div className="text-hl-muted text-xs p-4">
            This link is invalid or has been revoked.
          </div>
        )}

        {isLoading && (
          <div className="text-hl-muted text-xs p-4">Loading...</div>
        )}

        {is403 && (
          <div className="text-hl-muted text-xs p-4">
            This link is invalid or has been revoked.
          </div>
        )}

        {is404 && (
          <div className="text-hl-muted text-xs p-4">Game not found.</div>
        )}

        {isError && !is403 && !is404 && (
          <div className="text-hl-muted text-xs p-4">Something went wrong.</div>
        )}

        {game && (
          <ClockList
            gameId={id!}
            clocks={game.clocks}
            isGm={false}
          />
        )}
      </div>

      {/* Floating players panel */}
      {game && <PlayersPanel gameId={id!} participants={game.participants} />}
    </div>
  )
}
