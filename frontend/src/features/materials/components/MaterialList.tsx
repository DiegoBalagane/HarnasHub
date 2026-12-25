import { materialCategoryLabels } from '../labels'
import { useMaterials } from '../hooks/useMaterials'
import { SectionLoading, SectionError } from '../../../components/ui/SectionStates'

/** Lists training materials as clickable links, grouped visually by category. */
export function MaterialList() {
  const { data: materials, isLoading, isError } = useMaterials()

  if (isLoading) {
    return <SectionLoading label="Ładowanie materiałów…" />
  }

  if (isError) {
    return <SectionError message="Nie udało się pobrać materiałów." />
  }

  if (materials?.length === 0) {
    return <p className="text-text-muted">Brak materiałów treningowych.</p>
  }

  return (
    <ul className="flex w-full flex-col gap-3">
      {materials?.map((material) => (
        <li key={material.id} className="rounded-md border border-surface-border p-4">
          <a
            href={material.url}
            target="_blank"
            rel="noreferrer"
            className="font-medium text-primary-400 hover:underline"
          >
            {material.title}
          </a>
          {material.category && (
            <p className="text-sm text-text-subtle">{materialCategoryLabels[material.category]}</p>
          )}
          {material.description && <p className="mt-1 text-sm text-text-muted">{material.description}</p>}
        </li>
      ))}
    </ul>
  )
}
