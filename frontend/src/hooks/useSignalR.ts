import * as signalR from '@microsoft/signalr'
import { useEffect, useRef } from 'react'
import type { ClockDto } from '../services/api'

interface SignalRHandlers {
  onClockAdded?: (clock: ClockDto) => void
  onClockUpdated?: (clock: ClockDto) => void
  onClockRemoved?: (clockId: string) => void
}

export function useSignalR(gameId: string, handlers: SignalRHandlers) {
  // Store handlers in a ref so changing them doesn't trigger reconnection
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

    connection
      .start()
      .then(() => connection.invoke('JoinGame', gameId))
      .catch(console.error)

    return () => {
      connection.stop()
    }
  }, [gameId]) // reconnect only if gameId changes
}
