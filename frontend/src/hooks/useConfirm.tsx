// frontend/src/hooks/useConfirm.tsx
// Promise-based confirmation in the site's style, replacing window.confirm:
//
//   const { confirm, confirmDialog } = useConfirm()
//   if (!(await confirm({ title: 'Delete this faction?', message: "This can't be undone." }))) return
//   ...
//   return <>{...}{confirmDialog}</>
import { useCallback, useRef, useState } from 'react'
import { ConfirmDialog, type ConfirmOptions } from '../components/ConfirmDialog'

export function useConfirm() {
  const [pending, setPending] = useState<ConfirmOptions | null>(null)
  const resolver = useRef<((ok: boolean) => void) | null>(null)

  const confirm = useCallback((options: ConfirmOptions) => {
    resolver.current?.(false) // a newer request replaces an unanswered one
    setPending(options)
    return new Promise<boolean>(resolve => { resolver.current = resolve })
  }, [])

  const close = useCallback((ok: boolean) => {
    resolver.current?.(ok)
    resolver.current = null
    setPending(null)
  }, [])

  const confirmDialog = pending ? <ConfirmDialog {...pending} onClose={close} /> : null
  return { confirm, confirmDialog }
}
