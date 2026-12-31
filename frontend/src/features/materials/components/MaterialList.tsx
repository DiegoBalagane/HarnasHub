import { Button } from '../../../components/ui/Button'
import { Card } from '../../../components/ui/Card'
import { EmptyState } from '../../../components/ui/EmptyState'
import { SectionLoading, SectionError } from '../../../components/ui/SectionStates'
import { useShowMore } from '../../../components/useShowMore'
import { useMaterials } from '../hooks/useMaterials'
import { materialCategoryLabels } from '../labels'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'

/** Lists training materials as clickable links, grouped visually by category. */
export function MaterialList() {
  const { data: materials, isLoading, isError } = useMaterials()
  const canManage = useIsCoachOrManager()
  const { visible, hasMore, showMore } = useShowMore(materials, 20)

  if (isLoading) {
    return <SectionLoading label="Ładowanie materiałów…" />
  }

  if (isError) {
    return <SectionError message="Nie udało się pobrać materiałów." />
  }

  if (materials?.length === 0) {
    return (
      <div className="w-full">
        <EmptyState
          title="Brak materiałów treningowych."
          description={
            canManage ? 'Dodaj pierwszy przyciskiem „+ Dodaj materiał”.' : 'Dodaje je trener lub manager.'
          }
        />
      </div>
    )
  }

  return (
    <ul className="flex w-full flex-col gap-3">
      {visible?.map((material) => (
        <li key={material.id}>
          <Card>
            <a
              href={material.url}
              target="_blank"
              rel="noreferrer"
              className="inline-flex min-h-11 items-center font-medium break-words text-primary-400 hover:underline"
            >
              {material.title}
            </a>
            {material.category && (
              <p className="text-sm text-text-subtle">{materialCategoryLabels[material.category]}</p>
            )}
            {material.description && (
              <p className="mt-1 text-sm break-words text-text-muted">{material.description}</p>
            )}
          </Card>
        </li>
      ))}
      {hasMore && (
        <li>
          <Button variant="secondary" className="w-full" onClick={showMore}>
            Pokaż więcej
          </Button>
        </li>
      )}
    </ul>
  )
}
