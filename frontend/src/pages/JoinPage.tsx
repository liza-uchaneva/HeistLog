// frontend/src/pages/JoinPage.tsx
import { useEffect, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { useAuth } from '../hooks/useAuth'
import { api } from '../services/api'
import type { ConsumeResult } from '../services/api'

const ERROR_TEXT: Record<string, string> = {
  invalid: 'This invite link is invalid.',
  used_or_expired: 'This invite link has already been used or has expired.',
  already_participant: "You're already a member of this game.",
  unknown: 'Something went wrong. Please try again.',
}

export function JoinPage() {
  const { token } = useParams<{ token: string }>()
  const { user, isLoading } = useAuth()
  const navigate = useNavigate()
  const [result, setResult] = useState<ConsumeResult | null>(null)

  useEffect(() => {
    if (isLoading) return
    if (!token) return

    if (!user) {
      localStorage.setItem('pendingRedirect', `/join/${token}`)
      navigate('/login?joining=true', { replace: true })
      return
    }

    let cancelled = false

    api.consumeInvite(token).then(r => {
      if (cancelled) return
      setResult(r)
      if (r.ok) navigate(`/game/${r.game.id}`, { replace: true })
      else if (r.code === 'already_participant') navigate('/dashboard', { replace: true })
    }).catch(() => {
      if (cancelled) return
      setResult({ ok: false, code: 'unknown' })
    })

    return () => { cancelled = true }
  }, [isLoading, user, token, navigate])

  // Show spinner while auth is loading or while consume is in-flight
  if (isLoading || result === null) {
    return (
      <div className="min-h-screen flex items-center justify-center bg-[#0d0d0f]">
        <div className="w-full max-w-[280px] flex flex-col items-center gap-3 py-7">
          <div
            className="text-[#c8a96e] text-2xl font-bold tracking-[3px] uppercase"
            style={{ fontFamily: 'Georgia, serif' }}
          >
            HeistLog
          </div>
          <div className="w-full border-t border-[#2a2a35] my-1" />
          <div className="text-[#6b6b7a] text-xs">Joining…</div>
        </div>
      </div>
    )
  }

  // Redirecting (to /login or to /game/:id)
  if (!result || result.ok) return null

  // Error state
  return (
    <div className="min-h-screen flex items-center justify-center bg-[#0d0d0f]">
      <div className="w-full max-w-[280px] flex flex-col items-center gap-3 py-7">
        <div
          className="text-[#c8a96e] text-2xl font-bold tracking-[3px] uppercase"
          style={{ fontFamily: 'Georgia, serif' }}
        >
          HeistLog
        </div>
        <div className="w-full border-t border-[#2a2a35] my-1" />
        <div className="w-full bg-[#1a1a24] border border-[#2a2a35] rounded px-3 py-3 flex flex-col items-center gap-2">
          <div className="text-[#e8e8f0] text-xs text-center">
            {ERROR_TEXT[result.code]}
          </div>
          <Link
            to="/dashboard"
            className="text-[#c8a96e] text-[11px] hover:underline"
          >
            Go to Dashboard
          </Link>
        </div>
      </div>
    </div>
  )
}
