// frontend/src/pages/SheetPage.tsx
// Rendered inside GamePage (section="sheet") so it shares the game's top bar and nav.
import { useMemo } from 'react'
import { useParams, Link } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { useAuth } from '../hooks/useAuth'
import { api } from '../services/api'
import { sheetsApi, type SheetSchema } from '../services/sheets'
import { SheetProvider } from '../context/SheetContext'
import { SheetRenderer } from '../components/sheets/SheetRenderer'

export function SheetPage() {
  const { id, sheetId } = useParams<{ id: string; sheetId: string }>()
  const { user } = useAuth()

  const { data: instance, isLoading, isError } = useQuery({
    queryKey: ['sheet', id, sheetId],
    queryFn: () => sheetsApi.getSheet(id!, sheetId!),
    enabled: !!id && !!sheetId,
  })

  const { data: game } = useQuery({
    queryKey: ['game', id],
    queryFn: () => api.getGame(id!),
    enabled: !!id,
  })

  const schema = useMemo<SheetSchema | null>(
    () => (instance ? (JSON.parse(instance.schemaJson) as SheetSchema) : null),
    [instance]
  )

  const isGm = game?.myRole === 'GM'
  const canEdit = instance
    ? instance.ownerType === 'crew'
      ? isGm || instance.playersCanEdit
      : instance.ownerId === user?.id
    : false

  // Back goes to the list this sheet belongs to.
  const backTo = instance?.ownerType === 'crew' ? `/game/${id}/crew` : `/game/${id}/characters`
  const backLabel = instance?.ownerType === 'crew' ? 'Back to crew' : 'Back to characters'

  return (
    <div className="flex flex-col gap-3 rounded border border-hl-border bg-hl-surface p-4">
      <div className="flex items-center gap-3">
        <Link
          to={backTo}
          title={backLabel}
          aria-label={backLabel}
          className="text-[18px] leading-none text-hl-icon hover:text-hl-text-2 transition-colors cursor-pointer"
        >
          ←
        </Link>
        <span className="text-[12px] font-semibold text-hl-text">{instance?.templateName}</span>
      </div>

      {isLoading && <div className="text-hl-muted text-xs">Loading…</div>}
      {isError && <div className="text-hl-muted text-xs">Sheet not found.</div>}
      {instance && schema && (
        <SheetProvider
          gameId={id!}
          instanceId={sheetId!}
          schema={schema}
          initialValues={instance.values}
          canEdit={canEdit}
        >
          <SheetRenderer />
        </SheetProvider>
      )}
    </div>
  )
}
