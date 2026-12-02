import { useSearchParams } from 'react-router-dom'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '../../services/api'
import type { GameDetailDto, PersonDto, PlaceDto } from '../../services/api'
import { ClockList } from '../ClockList'
import { EntityList } from '../EntityList'
import { FactionDirectory } from '../factions/FactionDirectory'
import { FactionMap } from '../factions/FactionMap'

type Tab = 'clocks' | 'people' | 'places' | 'factions' | 'map'
const TABS: Tab[] = ['clocks', 'people', 'places', 'factions', 'map']

interface GameSectionProps {
  game: GameDetailDto
  gameId: string
  isGm: boolean
  currentUserId: string
  gmUserId: string
}

// The original Game content (clocks/people/places). Real-time cache updates are driven by
// GamePage's SignalR handlers (always mounted); this component only reads those caches.
export function GameSection({ game, gameId, isGm, currentUserId, gmUserId }: GameSectionProps) {
  // The open tab lives in the URL (?tab=…) so a faction page's back arrow can return to it.
  const [searchParams, setSearchParams] = useSearchParams()
  const tabParam = searchParams.get('tab') as Tab | null
  // Old links (?tab=factions&view=map) still open the map.
  const legacyMap = tabParam === 'factions' && searchParams.get('view') === 'map'
  const activeTab: Tab = legacyMap ? 'map' : tabParam && TABS.includes(tabParam) ? tabParam : 'clocks'
  const setActiveTab = (tab: Tab) =>
    setSearchParams(prev => {
      const next = new URLSearchParams(prev)
      next.set('tab', tab)
      next.delete('view')
      next.delete('person') // a focused card is a one-off, not sticky across tabs
      return next
    }, { replace: true })
  const queryClient = useQueryClient()

  const { data: people = [] } = useQuery({
    queryKey: ['people', gameId],
    queryFn: () => api.getPeople(gameId),
    enabled: activeTab === 'people',
    staleTime: 30_000,
  })

  const { data: places = [] } = useQuery({
    queryKey: ['places', gameId],
    queryFn: () => api.getPlaces(gameId),
    enabled: activeTab === 'places',
    staleTime: 30_000,
  })

  return (
    <>
      {/* Tab bar */}
      <div className="flex gap-1">
        {TABS.map(tab => (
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
        <ClockList gameId={gameId} clocks={game.clocks} isGm={isGm} />
      )}

      {activeTab === 'people' && (
        <EntityList
          gameId={gameId}
          entityType="person"
          entities={people}
          isGm={isGm}
          currentUserId={currentUserId}
          gmUserId={gmUserId}
          availableClocks={game.clocks}
          onEntitiesChanged={(updated) =>
            queryClient.setQueryData<PersonDto[]>(['people', gameId], updated as PersonDto[])
          }
        />
      )}

      {activeTab === 'places' && (
        <EntityList
          gameId={gameId}
          entityType="place"
          entities={places}
          isGm={isGm}
          currentUserId={currentUserId}
          gmUserId={gmUserId}
          availableClocks={game.clocks}
          onEntitiesChanged={(updated) =>
            queryClient.setQueryData<PlaceDto[]>(['places', gameId], updated as PlaceDto[])
          }
        />
      )}
      {activeTab === 'map' && (
        <div className="bg-hl-surface border border-hl-border rounded px-3 py-2.5">
          <FactionMap gameId={gameId} isGm={isGm} />
        </div>
      )}

      {activeTab === 'factions' && (
        <FactionDirectory gameId={gameId} isGm={isGm} availableClocks={game.clocks} />
      )}
    </>
  )
}
