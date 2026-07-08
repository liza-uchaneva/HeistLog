interface DraftSaveBarProps {
  saving: boolean
  onSave: () => void
  onDiscard: () => void
}

export function DraftSaveBar({ saving, onSave, onDiscard }: DraftSaveBarProps) {
  return (
    <div className="sticky bottom-0 mt-4 flex items-center justify-end gap-2 border-t border-hl-border bg-hl-inset px-3 py-2">
      <span className="mr-auto text-[10px] text-hl-muted">Draft — not visible to players until you save.</span>
      <button
        onClick={onDiscard}
        disabled={saving}
        className="rounded-full px-3 py-1 text-[10px] text-hl-muted hover:text-hl-text-2 transition-colors cursor-pointer disabled:opacity-50"
      >
        Discard
      </button>
      <button
        onClick={onSave}
        disabled={saving}
        className="rounded-full border border-hl-gold-border bg-hl-gold-bg px-3 py-1 text-[10px] text-hl-gold transition-colors cursor-pointer disabled:opacity-50"
      >
        {saving ? 'Saving…' : 'Save crew sheet'}
      </button>
    </div>
  )
}
