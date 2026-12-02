import { useEffect, useRef, useState } from 'react'

interface EntityImageModalProps {
  imageUrl: string | null
  entityName: string
  isGm: boolean
  onUpload: (file: File) => Promise<void>
  onRemove: () => Promise<void>
  onClose: () => void
}

export function EntityImageModal({
  imageUrl, entityName, isGm, onUpload, onRemove, onClose,
}: EntityImageModalProps) {
  const fileInputRef = useRef<HTMLInputElement>(null)
  const [uploading, setUploading] = useState(false)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    function onKey(e: KeyboardEvent) {
      if (e.key === 'Escape') onClose()
    }
    document.addEventListener('keydown', onKey)
    return () => document.removeEventListener('keydown', onKey)
  }, [onClose])

  async function handleFileChange(e: React.ChangeEvent<HTMLInputElement>) {
    const file = e.target.files?.[0]
    e.target.value = ''
    if (!file) return
    setError(null)
    setUploading(true)
    try {
      await onUpload(file)
      onClose()
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Upload failed.')
    } finally {
      setUploading(false)
    }
  }

  async function handleRemove() {
    await onRemove()
    onClose()
  }

  return (
    <div
      className="fixed inset-0 z-50 flex items-center justify-center bg-black/80"
      onClick={onClose}
    >
      <div
        className="bg-hl-surface border border-hl-border rounded-lg overflow-hidden w-full max-w-md mx-4"
        onClick={e => e.stopPropagation()}
      >
        {/* Header */}
        <div className="flex items-center justify-between px-4 py-3 border-b border-hl-border">
          <span className="text-hl-text text-[13px] font-medium">{entityName}</span>
          <button
            onClick={onClose}
            className="text-hl-muted hover:text-hl-text text-[16px] leading-none cursor-pointer transition-colors"
          >
            ✕
          </button>
        </div>

        {/* Image / upload prompt / empty state */}
        <div className="p-4">
          {uploading && <div className="mb-2 text-hl-muted text-[11px]">Uploading…</div>}
          {error && <div className="mb-2 text-hl-red text-[11px]">{error}</div>}
          {imageUrl ? (
            <img
              src={imageUrl}
              alt={entityName}
              className="w-full max-h-[400px] object-contain rounded"
            />
          ) : isGm ? (
            <div
              onClick={() => fileInputRef.current?.click()}
              className="w-full h-48 border border-dashed border-hl-border-mid rounded flex flex-col items-center justify-center gap-2 cursor-pointer hover:border-hl-gold hover:text-hl-gold transition-colors text-hl-border-mid"
            >
              <span className="text-2xl">+</span>
              <span className="text-[11px]">Click to upload a picture</span>
            </div>
          ) : (
            <div className="w-full h-48 bg-hl-inset rounded flex items-center justify-center text-hl-border-mid text-2xl">
              ◯
            </div>
          )}
        </div>

        {/* Footer */}
        {isGm ? (
          <div className="flex gap-2 px-4 pb-4">
            <button
              onClick={() => fileInputRef.current?.click()}
              className="flex-1 bg-hl-gold-bg border border-hl-gold-border text-hl-gold text-[11px] py-1.5 rounded hover:bg-hl-gold-border cursor-pointer"
            >
              {imageUrl ? 'Change picture' : 'Upload picture'}
            </button>
            {imageUrl && (
              <button
                onClick={handleRemove}
                className="bg-hl-surface border border-hl-border text-hl-red text-[11px] px-3 py-1.5 rounded hover:text-red-400 cursor-pointer"
              >
                Remove
              </button>
            )}
          </div>
        ) : (
          <div className="px-4 pb-4 text-center text-hl-border-mid text-[9px]">
            Press Esc to close
          </div>
        )}

        <input
          ref={fileInputRef}
          type="file"
          accept="image/*"
          className="hidden"
          onChange={handleFileChange}
        />
      </div>
    </div>
  )
}
