// frontend/src/hooks/useSignalR.ts
import * as signalR from '@microsoft/signalr'
import { useEffect, useRef } from 'react'
import type { ClockDto } from '../services/api'

interface SignalRHandlers {
  onClockAdded?: (clock: ClockDto) => void
  onClockUpdated?: (clock: ClockDto) => void
  onClockRemoved?: (clockId: string) => void
}

interface UseSignalROptions {
  joinMethod?: string   // default: 'JoinGame'
  joinArgs?: unknown[]  // default: [gameId]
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

    const method = options?.joinMethod ?? 'JoinGame'
    const args = options?.joinArgs ?? [gameId]

    connection
      .start()
      .then(() => connection.invoke(method, ...args))
      .catch(console.error)

    return () => {
      connection.stop()
    }
  }, [gameId]) // reconnect only if gameId changes
}
