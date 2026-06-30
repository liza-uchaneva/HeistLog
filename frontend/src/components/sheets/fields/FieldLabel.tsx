export function FieldLabel({ text }: { text?: string }) {
  if (!text) return null
  return <div className="text-hl-gold text-[10px] tracking-[2px] uppercase mb-1">{text}</div>
}
