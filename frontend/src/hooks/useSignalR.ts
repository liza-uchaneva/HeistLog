// frontend/src/hooks/useSignalR.ts
import * as signalR from '@microsoft/signalr'
import { useEffect, useRef } from 'react'
import type { ClockDto, PersonDto, PlaceDto, EntityNoteDto, GameDetailDto } from '../services/api'

interface SignalRHandlers {
  onClockAdded?: (clock: ClockDto) => void
  onClockUpdated?: (clock: ClockDto) => void
  onClockRemoved?: (clockId: string) => void

  onPersonAdded?: (person: PersonDto) => void
  onPersonUpdated?: (person: PersonDto) => void
  onPersonRemoved?: (personId: string) => void
  onPersonNoteAdded?: (entityId: string, note: EntityNoteDto) => void
  onPersonNoteRemoved?: (entityId: string, noteId: string) => void

  onPlaceAdded?: (place: PlaceDto) => void
  onPlaceUpdated?: (place: PlaceDto) => void
  onPlaceRemoved?: (placeId: string) => void
  onPlaceNoteAdded?: (entityId: string, note: EntityNoteDto) => void
  onPlaceNoteRemoved?: (entityId: string, noteId: string) => void

  onGameDeleted?: () => void
  onPlayerRemoved?: (userId: string) => void
  onGameUpdated?: (game: GameDetailDto) => void

  onSheetInstanceCreated?: (p: { instanceId: string; templateName: string; ownerType: string; ownerId: string | null }) => void
  onSheetInstanceDeleted?: (p: { instanceId: string }) => void
  onSheetFieldUpdated?: (p: { instanceId: string; fieldPath: string; value: unknown; updatedByUserId: string }) => void
  onSheetSettingsUpdated?: (p: { instanceId: string; playersCanEdit: boolean }) => void
  onSheetNoteAdded?: (p: { instanceId: string; note: EntityNoteDto }) => void
  onSheetNoteRemoved?: (p: { instanceId: string; noteId: string }) => void
  onPlaybookAdded?: (p: { gameId: string; playbook: { id: string; templateId: string; name: string; sortOrder: number } }) => void
  onPlaybookRemoved?: (p: { gameId: string; playbookId: string }) => void

  // Anything about factions changed; refetch what is shown.
  onFactionsChanged?: () => void
}

interface UseSignalROptions {
  joinMethod?: string
  joinArgs?: any[]
}

export function useSignalR(
  gameId: string,
  handlers: SignalRHandlers,
  options?: UseSignalROptions
) {
  const handlersRef = useRef<SignalRHandlers>(handlers)
  handlersRef.current = handlers

  useEffect(() => {
    const connection = new signalR.HubConnectionBuilder()
      .withUrl('/hubs/game', { withCredentials: true })
      .withAutomaticReconnect()
      .build()

    connection.on('ClockAdded', (clock: ClockDto) =>
      handlersRef.current.onClockAdded?.(clock))
    connection.on('ClockUpdated', (clock: ClockDto) =>
      handlersRef.current.onClockUpdated?.(clock))
    connection.on('ClockRemoved', (clockId: string) =>
      handlersRef.current.onClockRemoved?.(clockId))

    connection.on('PersonAdded', (person: PersonDto) =>
      handlersRef.current.onPersonAdded?.(person))
    connection.on('PersonUpdated', (person: PersonDto) =>
      handlersRef.current.onPersonUpdated?.(person))
    connection.on('PersonRemoved', (personId: string) =>
      handlersRef.current.onPersonRemoved?.(personId))
    connection.on('PersonNoteAdded', (entityId: string, note: EntityNoteDto) =>
      handlersRef.current.onPersonNoteAdded?.(entityId, note))
    connection.on('PersonNoteRemoved', (entityId: string, noteId: string) =>
      handlersRef.current.onPersonNoteRemoved?.(entityId, noteId))

    connection.on('PlaceAdded', (place: PlaceDto) =>
      handlersRef.current.onPlaceAdded?.(place))
    connection.on('PlaceUpdated', (place: PlaceDto) =>
      handlersRef.current.onPlaceUpdated?.(place))
    connection.on('PlaceRemoved', (placeId: string) =>
      handlersRef.current.onPlaceRemoved?.(placeId))
    connection.on('PlaceNoteAdded', (entityId: string, note: EntityNoteDto) =>
      handlersRef.current.onPlaceNoteAdded?.(entityId, note))
    connection.on('PlaceNoteRemoved', (entityId: string, noteId: string) =>
      handlersRef.current.onPlaceNoteRemoved?.(entityId, noteId))

    connection.on('GameDeleted', () =>
      handlersRef.current.onGameDeleted?.())
    connection.on('PlayerRemoved', (userId: string) =>
      handlersRef.current.onPlayerRemoved?.(userId))
    connection.on('GameUpdated', (game: GameDetailDto) =>
      handlersRef.current.onGameUpdated?.(game))

    connection.on('SheetInstanceCreated', (p: { instanceId: string; templateName: string; ownerType: string; ownerId: string | null }) =>
      handlersRef.current.onSheetInstanceCreated?.(p))
    connection.on('SheetInstanceDeleted', (p: { instanceId: string }) =>
      handlersRef.current.onSheetInstanceDeleted?.(p))
    connection.on('SheetFieldUpdated', (p: { instanceId: string; fieldPath: string; value: unknown; updatedByUserId: string }) =>
      handlersRef.current.onSheetFieldUpdated?.(p))
    connection.on('SheetSettingsUpdated', (p: { instanceId: string; playersCanEdit: boolean }) =>
      handlersRef.current.onSheetSettingsUpdated?.(p))
    connection.on('SheetNoteAdded', (p: { instanceId: string; note: EntityNoteDto }) =>
      handlersRef.current.onSheetNoteAdded?.(p))
    connection.on('SheetNoteRemoved', (p: { instanceId: string; noteId: string }) =>
      handlersRef.current.onSheetNoteRemoved?.(p))
    connection.on('PlaybookAdded', (p: { gameId: string; playbook: { id: string; templateId: string; name: string; sortOrder: number } }) =>
      handlersRef.current.onPlaybookAdded?.(p))
    connection.on('PlaybookRemoved', (p: { gameId: string; playbookId: string }) =>
      handlersRef.current.onPlaybookRemoved?.(p))
    connection.on('FactionsChanged', () =>
      handlersRef.current.onFactionsChanged?.())

    const method = options?.joinMethod ?? 'JoinGame'
    const args = options?.joinArgs ?? [gameId]

    // Set by cleanup. React StrictMode (dev) mounts effects twice, so the first
    // connection is stopped mid-negotiation; that rejection is expected, not a failure.
    let disposed = false

    connection
      .start()
      .then(() => {
        if (!disposed) return connection.invoke(method, ...args)
      })
      .catch((err: unknown) => {
        if (disposed) return
        if (import.meta.env.DEV) console.error('SignalR connection failed:', err)
      })

    return () => {
      disposed = true
      connection.stop()
    }
  }, [gameId])
}
