// frontend/src/pages/GameEndedPage.tsx
import { Link, useSearchParams } from 'react-router-dom'

export function GameEndedPage() {
  const [params] = useSearchParams()
  const reason = params.get('reason')

  const isRemoved = reason === 'removed'

  return (
    <div className="min-h-screen bg-hl-bg flex items-center justify-center px-4">
      <div className="bg-hl-surface border border-hl-border rounded-lg max-w-sm w-full px-8 py-10 flex flex-col items-center gap-6 text-center">
        <div className="text-[48px] leading-none select-none">
          {isRemoved ? '⊗' : '◎'}
        </div>

        <div className="flex flex-col gap-2">
          <h1 className="text-hl-text text-[16px] font-semibold">
            {isRemoved ? 'Removed from game' : 'Game ended'}
          </h1>
          <p className="text-hl-muted text-[12px] leading-relaxed">
            {isRemoved
              ? 'The GM has removed you from this game.'
              : 'This game has been deleted by the GM.'}
          </p>
        </div>

        <Link
          to="/dashboard"
          className="bg-hl-gold-bg border border-hl-gold-border text-hl-gold text-[11px] px-5 py-2 rounded hover:bg-hl-gold-border transition-colors"
        >
          Back to dashboard
        </Link>
      </div>
    </div>
  )
}
