import type { ReactNode } from 'react'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom'
import { useAuth } from './hooks/useAuth'
import { LoginPage } from './pages/LoginPage'

const queryClient = new QueryClient()

function ProtectedRoute({ children }: { children: ReactNode }) {
  const { user, isLoading } = useAuth()
  if (isLoading) return <div className="text-white p-8">Loading...</div>
  if (!user) return <Navigate to="/login" replace />
  return <>{children}</>
}

function DashboardPlaceholder() {
  const { user, logout } = useAuth()
  return (
    <div className="min-h-screen bg-gray-900 text-white p-8">
      <p className="text-lg">Welcome, {user?.displayName}</p>
      <p className="text-gray-400 text-sm mt-1">{user?.email}</p>
      <p className="text-gray-400 text-sm mt-1">
        Linked providers: {user?.linkedProviders.join(', ')}
      </p>
      <button
        onClick={logout}
        className="mt-6 text-red-400 underline text-sm"
      >
        Logout
      </button>
    </div>
  )
}

function AppRoutes() {
  return (
    <Routes>
      <Route path="/login" element={<LoginPage />} />
      <Route
        path="/dashboard"
        element={
          <ProtectedRoute>
            <DashboardPlaceholder />
          </ProtectedRoute>
        }
      />
      <Route path="*" element={<Navigate to="/dashboard" replace />} />
    </Routes>
  )
}

export default function App() {
  return (
    <QueryClientProvider client={queryClient}>
      <BrowserRouter>
        <AppRoutes />
      </BrowserRouter>
    </QueryClientProvider>
  )
}
