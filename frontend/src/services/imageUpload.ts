// Person/place picture uploads: the server accepts at most 5 MB (ImageUploadRules.MaxBytes).
export const MAX_IMAGE_BYTES = 5 * 1024 * 1024
export const IMAGE_TOO_BIG = 'Image must be 5 MB or smaller.'

const MAX_EDGE = 2048
const QUALITY = 0.85

/**
 * Returns a file that fits the upload limit. Files already within 5 MB are sent unchanged.
 * Larger photos are scaled down (long edge ≤ 2048px) and re-encoded in the browser:
 * PNG/WebP → WebP (keeps transparency), anything else → JPEG. GIFs are never re-encoded
 * (that would drop the animation), so an oversized GIF is rejected.
 */
export async function prepareImageForUpload(file: File): Promise<File> {
  if (file.size <= MAX_IMAGE_BYTES) return file
  if (file.type === 'image/gif') throw new Error(IMAGE_TOO_BIG)

  const bitmap = await createImageBitmap(file).catch(() => {
    throw new Error("Couldn't read that image.")
  })
  const scale = Math.min(1, MAX_EDGE / Math.max(bitmap.width, bitmap.height))
  const canvas = document.createElement('canvas')
  canvas.width = Math.round(bitmap.width * scale)
  canvas.height = Math.round(bitmap.height * scale)
  canvas.getContext('2d')!.drawImage(bitmap, 0, 0, canvas.width, canvas.height)
  bitmap.close()

  const keepAlpha = file.type === 'image/png' || file.type === 'image/webp'
  const type = keepAlpha ? 'image/webp' : 'image/jpeg'
  const blob = await new Promise<Blob | null>(resolve => canvas.toBlob(resolve, type, QUALITY))
  if (!blob || blob.size > MAX_IMAGE_BYTES) throw new Error(IMAGE_TOO_BIG)

  const base = file.name.replace(/\.[^.]+$/, '') || 'image'
  return new File([blob], `${base}.${keepAlpha ? 'webp' : 'jpg'}`, { type })
}

/** Turns a failed upload response into a message a person can act on. */
export async function uploadErrorMessage(res: Response): Promise<string> {
  if (res.status === 413) return IMAGE_TOO_BIG
  const text = (await res.text().catch(() => '')).trim()
  // BadRequest("...") comes back as a JSON string or plain text.
  if (text && text.length < 200) return text.replace(/^"|"$/g, '')
  return `Upload failed (${res.status}).`
}
