// frontend/src/components/ConfirmDialog.tsx
// A confirmation dialog in the site's style, replacing window.confirm. Use it through
// useConfirm (hooks/useConfirm.tsx).
import { useEffect, useRef } from 'react'

export interface ConfirmOptions {
  title: string
  message?: string
  confirmLabel?: string // default "Delete"
  cancelLabel?: string  // default "Cancel"
  danger?: boolean      // red confirm button (default true)
}

export function ConfirmDialog({
  title, message, confirmLabel = 'Delete', cancelLabel = 'Cancel', danger = true, onClose,
}: ConfirmOptions & { onClose: (ok: boolean) => void }) {
  const confirmRef = useRef<HTMLButtonElement>(null)

  useEffect(() => {
    confirmRef.current?.focus()
    // Capture phase + stopPropagation so Escape closes only this dialog, not a modal under it.
    const onKey = (e: KeyboardEvent) => {
      if (e.key === 'Escape') { e.stopPropagation(); onClose(false) }
    }
    window.addEventListener('keydown', onKey, true)
    return () => window.removeEventListener('keydown', onKey, true)
  }, [onClose])

  return (
    <div
      className="fixed inset-0 z-[60] flex items-center justify-center bg-black/80"
      onClick={e => { e.stopPropagation(); onClose(false) }}
    >
      <div
        role="alertdialog"
        aria-modal="true"
        aria-labelledby="hl-confirm-title"
        className="bg-hl-surface border border-hl-border rounded-lg w-full max-w-sm mx-4 px-4 py-3.5 flex flex-col gap-3"
        onClick={e => e.stopPropagation()}
      >
        <div className="flex flex-col gap-1">
          <div id="hl-confirm-title" className="text-hl-text text-[13px] font-semibold">{title}</div>
          {message && <div className="text-hl-text-2 text-[11px] leading-relaxed">{message}</div>}
        </div>
        <div className="flex justify-end gap-2">
          <button
            type="button"
            onClick={() => onClose(false)}
            className="text-hl-muted text-[11px] px-3 py-1.5 rounded hover:text-hl-text-2 cursor-pointer"
          >
            {cancelLabel}
          </button>
          <button
            ref={confirmRef}
            type="button"
            onClick={() => onClose(true)}
            className={
              danger
                ? 'bg-hl-red-bg border border-hl-red-border text-hl-red text-[11px] px-3 py-1.5 rounded hover:text-red-400 cursor-pointer'
                : 'bg-hl-gold-bg border border-hl-gold-border text-hl-gold text-[11px] px-3 py-1.5 rounded hover:bg-hl-gold-border cursor-pointer'
            }
          >
            {confirmLabel}
          </button>
        </div>
      </div>
    </div>
  )
}
