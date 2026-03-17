import { useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '../services/api'

export function useAuth() {
  const queryClient = useQueryClient()

  const { data: user, isLoading } = useQuery({
    queryKey: ['me'],
    queryFn: api.me,
    retry: false,          // don't retry 401s — user is not logged in
    staleTime: 5 * 60_000, // treat user data as fresh for 5 minutes
  })

  const logout = async () => {
    await api.logout()
    queryClient.clear()
    window.location.href = '/login'
  }

  return { user, isLoading, logout }
}
