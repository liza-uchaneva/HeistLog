import { useEffect, useRef } from 'react'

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

  useEffect(() => {
    function onKey(e: KeyboardEvent) {
      if (e.key === 'Escape') onClose()
    }
    document.addEventListener('keydown', onKey)
    return () => document.removeEventListener('keydown', onKey)
  }, [onClose])

  async function handleFileChange(e: React.ChangeEvent<HTMLInputElement>) {
    const file = e.target.files?.[0]
    if (!file) return
    await onUpload(file)
    e.target.value = ''
    onClose()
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
        className="bg-[#1a1a24] border border-[#2a2a35] rounded-lg overflow-hidden w-full max-w-md mx-4"
        onClick={e => e.stopPropagation()}
      >
        {/* Header */}
        <div className="flex items-center justify-between px-4 py-3 border-b border-[#2a2a35]">
          <span className="text-[#e8e8f0] text-[13px] font-medium">{entityName}</span>
          <button
            onClick={onClose}
            className="text-[#6b6b7a] hover:text-[#e8e8f0] text-[16px] leading-none cursor-pointer transition-colors"
          >
            ✕
          </button>
        </div>

        {/* Image / upload prompt / empty state */}
        <div className="p-4">
          {imageUrl ? (
            <img
              src={imageUrl}
              alt={entityName}
              className="w-full max-h-[400px] object-contain rounded"
            />
          ) : isGm ? (
            <div
              onClick={() => fileInputRef.current?.click()}
              className="w-full h-48 border border-dashed border-[#3a3a4a] rounded flex flex-col items-center justify-center gap-2 cursor-pointer hover:border-[#c8a96e] hover:text-[#c8a96e] transition-colors text-[#3a3a4a]"
            >
              <span className="text-2xl">+</span>
              <span className="text-[11px]">Click to upload image</span>
            </div>
          ) : (
            <div className="w-full h-48 bg-[#13131c] rounded flex items-center justify-center text-[#3a3a4a] text-2xl">
              ◯
            </div>
          )}
        </div>

        {/* Footer */}
        {isGm ? (
          <div className="flex gap-2 px-4 pb-4">
            <button
              onClick={() => fileInputRef.current?.click()}
              className="flex-1 bg-[#2a2218] border border-[#3a3020] text-[#c8a96e] text-[11px] py-1.5 rounded hover:bg-[#3a3020] cursor-pointer"
            >
              {imageUrl ? 'Change image' : 'Upload image'}
            </button>
            {imageUrl && (
              <button
                onClick={handleRemove}
                className="bg-[#1a1a24] border border-[#2a2a35] text-[#c87070] text-[11px] px-3 py-1.5 rounded hover:text-red-400 cursor-pointer"
              >
                Remove
              </button>
            )}
          </div>
        ) : (
          <div className="px-4 pb-4 text-center text-[#3a3a4a] text-[9px]">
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
