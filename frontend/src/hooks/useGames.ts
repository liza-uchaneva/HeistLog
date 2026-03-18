// frontend/src/hooks/useGames.ts
import { useQuery } from '@tanstack/react-query'
import { api } from '../services/api'

export function useGames() {
  const { data: games = [], isLoading, isError } = useQuery({
    queryKey: ['games'],
    queryFn: api.getGames,
    staleTime: 30_000,
  })

  return { games, isLoading, isError }
}
