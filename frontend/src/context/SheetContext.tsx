// frontend/src/context/SheetContext.tsx
import { createContext, useContext, useState, useCallback, type ReactNode } from 'react'
import { sheetsApi, type SheetSchema, type SheetValueWire } from '../services/sheets'
import { useSignalR } from '../hooks/useSignalR'

interface SheetContextValue {
  schema: SheetSchema
  canEdit: boolean
  values: Map<string, unknown>
  updateField: (path: string, value: unknown | null) => void
}

const Ctx = createContext<SheetContextValue | null>(null)

export function useSheet(): SheetContextValue {
  const c = useContext(Ctx)
  if (!c) throw new Error('useSheet must be used within SheetProvider')
  return c
}

/** Read/write a single leaf value by its fieldPath. */
export function useField(path: string) {
  const { values, updateField, canEdit } = useSheet()
  return {
    value: values.get(path),
    setValue: (v: unknown | null) => updateField(path, v),
    canEdit,
  }
}

interface SheetProviderProps {
  gameId: string
  instanceId?: string        // undefined = draft mode (edits stay local, no network)
  schema: SheetSchema
  initialValues: SheetValueWire[]
  canEdit: boolean
  children: ReactNode
}

export function SheetProvider({ gameId, instanceId, schema, initialValues, canEdit, children }: SheetProviderProps) {
  const [values, setValues] = useState<Map<string, unknown>>(() => {
    const m = new Map<string, unknown>()
    for (const v of initialValues) m.set(v.fieldPath, v.value)
    return m
  })

  const applyLocal = useCallback((path: string, value: unknown | null) => {
    setValues(prev => {
      const next = new Map(prev)
      if (value === null || value === undefined) next.delete(path)
      else next.set(path, value)
      return next
    })
  }, [])

  const updateField = useCallback((path: string, value: unknown | null) => {
    applyLocal(path, value)                              // optimistic / draft-local
    if (!instanceId) return                              // draft mode: never hits the network
    sheetsApi.patchField(gameId, instanceId, path, value).catch((err: unknown) => {
      if (import.meta.env.DEV) console.error('patchField failed', err)
    })
  }, [gameId, instanceId, applyLocal])

  useSignalR(gameId, {
    onSheetFieldUpdated: (p) => {
      if (p.instanceId !== instanceId) return
      applyLocal(p.fieldPath, p.value as unknown | null)
    },
  })

  return (
    <Ctx.Provider value={{ schema, canEdit, values, updateField }}>
      {children}
    </Ctx.Provider>
  )
}
