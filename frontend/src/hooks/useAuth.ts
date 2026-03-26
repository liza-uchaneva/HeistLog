import { useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '../services/api'

export function useAuth() {
  const queryClient = useQueryClient()

  const { data: user, isLoading, isError } = useQuery({
    queryKey: ['me'],
    queryFn: api.me,
    retry: false,
    staleTime: 5 * 60_000,
  })

  const logout = async () => {
    try {
      await api.logout()
    } finally {
      // Always clear local cache and redirect, even if server logout fails
      queryClient.clear()
      localStorage.removeItem('pendingRedirect')
      window.location.href = '/login'
    }
  }

  return { user, isLoading, isError, logout }
}
