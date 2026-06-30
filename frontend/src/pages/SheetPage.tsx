// frontend/src/pages/SheetPage.tsx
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

  return (
    <div className="min-h-screen bg-hl-bg">
      <div className="bg-hl-inset border-b border-hl-border px-4 py-2.5 flex items-center gap-3 text-[11px]">
        <Link to={`/game/${id}`} className="text-hl-muted hover:text-hl-text-2 transition-colors cursor-pointer">← Game</Link>
        {instance && <span className="text-hl-text text-[12px] font-semibold">{instance.templateName}</span>}
      </div>

      <div className="p-3 max-w-2xl mx-auto">
        {isLoading && <div className="text-hl-muted text-xs p-4">Loading…</div>}
        {isError && <div className="text-hl-muted text-xs p-4">Sheet not found.</div>}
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
    </div>
  )
}
