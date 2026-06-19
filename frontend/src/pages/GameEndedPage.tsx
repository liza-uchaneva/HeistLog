// frontend/src/pages/GameEndedPage.tsx
import { Link, useSearchParams } from 'react-router-dom'

export function GameEndedPage() {
  const [params] = useSearchParams()
  const reason = params.get('reason')

  const isRemoved = reason === 'removed'

  return (
    <div className="min-h-screen bg-[#0d0d0f] flex items-center justify-center px-4">
      <div className="bg-[#1a1a24] border border-[#2a2a35] rounded-lg max-w-sm w-full px-8 py-10 flex flex-col items-center gap-6 text-center">
        <div className="text-[48px] leading-none select-none">
          {isRemoved ? '⊗' : '◎'}
        </div>

        <div className="flex flex-col gap-2">
          <h1 className="text-[#e8e8f0] text-[16px] font-semibold">
            {isRemoved ? 'Removed from game' : 'Game ended'}
          </h1>
          <p className="text-[#6b6b7a] text-[12px] leading-relaxed">
            {isRemoved
              ? 'The GM has removed you from this game.'
              : 'This game has been deleted by the GM.'}
          </p>
        </div>

        <Link
          to="/dashboard"
          className="bg-[#2a2218] border border-[#3a3020] text-[#c8a96e] text-[11px] px-5 py-2 rounded hover:bg-[#3a3020] transition-colors"
        >
          Back to dashboard
        </Link>
      </div>
    </div>
  )
}
