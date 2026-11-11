// frontend/src/App.tsx
import { useEffect } from 'react'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { BrowserRouter, Navigate, Route, Routes, useNavigate } from 'react-router-dom'
import { useAuth } from './hooks/useAuth'
import { ProtectedRoute } from './components/ProtectedRoute'
import { LoginPage } from './pages/LoginPage'
import { DashboardPage } from './pages/DashboardPage'
import { GamePage } from './pages/GamePage'
import { JoinPage } from './pages/JoinPage'
import { ObservePage } from './pages/ObservePage'
import { GameEndedPage } from './pages/GameEndedPage'
import { SheetPage } from './pages/SheetPage'

const queryClient = new QueryClient()

function PendingRedirectHandler() {
  const { user, isLoading } = useAuth()
  const navigate = useNavigate()

  useEffect(() => {
    if (isLoading || !user) return
    const pending = localStorage.getItem('pendingRedirect')
    if (pending && pending.startsWith('/')) {
      localStorage.removeItem('pendingRedirect')
      navigate(pending, { replace: true })
    } else if (pending) {
      localStorage.removeItem('pendingRedirect')
    }
  }, [isLoading, user, navigate])

  return null
}

function AppRoutes() {
  return (
    <>
      <PendingRedirectHandler />
      <Routes>
        <Route path="/login" element={<LoginPage />} />
        <Route path="/join/:token" element={<JoinPage />} />
        {/* /observe/:id must be outside ProtectedRoute — no auth required */}
        <Route path="/observe/:id" element={<ObservePage />} />
        <Route element={<ProtectedRoute />}>
          <Route path="/dashboard" element={<DashboardPage />} />
          <Route path="/game/:id" element={<GamePage />} />
          <Route path="/game/:id/crew" element={<GamePage section="crew" />} />
          <Route path="/game/:id/characters" element={<GamePage section="characters" />} />
          <Route path="/game/:id/sheets/:sheetId" element={<SheetPage />} />
          <Route path="/game-ended" element={<GameEndedPage />} />
        </Route>
        <Route path="*" element={<Navigate to="/dashboard" replace />} />
      </Routes>
    </>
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
