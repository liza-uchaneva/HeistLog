import { useParams } from 'react-router-dom'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { useAuth } from '../hooks/useAuth'
import { useSignalR } from '../hooks/useSignalR'
import { api } from '../services/api'
import { sheetsApi } from '../services/sheets'
import { PlaybookManager } from '../components/sheets/PlaybookManager'
import { PlaybookPicker } from '../components/sheets/PlaybookPicker'
import { CharacterRoster } from '../components/sheets/CharacterRoster'

export function CharactersPage() {
  const { id } = useParams<{ id: string }>()
  const { user } = useAuth()
  const queryClient = useQueryClient()

  const { data: game } = useQuery({
    queryKey: ['game', id],
    queryFn: () => api.getGame(id!),
    enabled: !!id,
  })
  const isGm = game?.myRole === 'GM'

  const { data: sheets = [] } = useQuery({
    queryKey: ['sheets', id],
    queryFn: () => sheetsApi.listSheets(id!),
    enabled: !!id,
  })
  const characters = sheets.filter(s => s.ownerType === 'character')
  const myCharacter = characters.find(c => c.ownerId === user?.id)

  useSignalR(id!, {
    onSheetInstanceCreated: () => { queryClient.invalidateQueries({ queryKey: ['sheets', id] }) },
    onSheetInstanceDeleted: () => { queryClient.invalidateQueries({ queryKey: ['sheets', id] }) },
    onPlaybookAdded: () => { queryClient.invalidateQueries({ queryKey: ['playbooks', id] }) },
    onPlaybookRemoved: () => { queryClient.invalidateQueries({ queryKey: ['playbooks', id] }) },
  })

  if (!game) return <div className="p-4 text-xs text-hl-muted">Loading…</div>

  return (
    <div className="flex flex-col gap-3">
      {isGm && <PlaybookManager gameId={id!} />}
      <CharacterRoster
        gameId={id!}
        participants={game.participants}
        characters={characters}
        currentUserId={user?.id ?? ''}
        isGm={isGm}
        onDelete={async sheetId => {
          await sheetsApi.deleteSheet(id!, sheetId)
          queryClient.invalidateQueries({ queryKey: ['sheets', id] })
        }}
      />
      {!isGm && !myCharacter && <PlaybookPicker gameId={id!} />}
    </div>
  )
}
