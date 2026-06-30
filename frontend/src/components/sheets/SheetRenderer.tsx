import { useSheet } from '../../context/SheetContext'
import { SheetSection } from './SheetSection'

export function SheetRenderer() {
  const { schema } = useSheet()
  return (
    <div>
      {schema.sections.map(section => (
        <SheetSection key={section.id} section={section} />
      ))}
    </div>
  )
}
