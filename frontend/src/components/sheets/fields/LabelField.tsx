/**
 * Static, non-editable text (e.g. a printed contact name). Not a stored value —
 * its content comes from the schema (a repeatable's `items`, or a standalone
 * field's `label`/`default`), so it renders identically in draft and live sheets.
 */
export function LabelField({ text }: { text: string }) {
  return <span className="text-hl-text text-[13px] whitespace-nowrap">{text}</span>
}
