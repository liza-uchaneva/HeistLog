// frontend/src/components/links/entityHref.ts
// Where a link's other end lives: a faction's page, or the People tab with that person's card open.
export function entityHref(gameId: string, kind: 'person' | 'faction', id: string): string {
  return kind === 'faction' ? `/game/${gameId}/factions/${id}` : `/game/${gameId}?tab=people&person=${id}`
}
