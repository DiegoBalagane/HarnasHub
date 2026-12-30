import { useSearchParams } from 'react-router-dom'
import { AddFormModal } from '../../components/AddFormModal'
import { Button } from '../../components/ui/Button'
import { useIsCoachOrManager } from '../../features/auth/hooks/useIsCoachOrManager'
import { AddMaterialForm } from '../../features/materials/components/AddMaterialForm'
import { AddNadeForm } from '../../features/nades/components/AddNadeForm'
import { AddTacticForm } from '../../features/tactics/components/AddTacticForm'
import { ImportTacticFromDemoButton } from '../../features/tactics/components/import/ImportTacticFromDemoButton'
import type { MapName } from '../../services/nadesApi'

interface PlaybookActionsProps {
  tab: string
  mapName?: MapName
}

/** The add button(s) of the current Playbook tab, shown in the page header. */
export function PlaybookActions({ tab, mapName }: PlaybookActionsProps) {
  const canManage = useIsCoachOrManager()
  const [searchParams, setSearchParams] = useSearchParams()

  function open(key: 'tactic' | 'board', id: string) {
    const next = new URLSearchParams(searchParams)
    next.set(key, id)
    // A newly opened tactic starts at its first moment.
    next.delete('step')
    setSearchParams(next)
  }

  if (tab === 'nades') {
    return (
      <AddFormModal buttonLabel="+ Dodaj granat" title="Dodaj granat">
        {(close) => <AddNadeForm onDone={close} defaultMapName={mapName} />}
      </AddFormModal>
    )
  }

  if (!canManage) return null

  if (tab === 'tactics') {
    return (
      <>
        <ImportTacticFromDemoButton onImported={(id) => open('tactic', id)} />
        <AddFormModal buttonLabel="+ Nowa taktyka" title="Nowa taktyka">
          {(close) => (
            <AddTacticForm
              defaultMapName={mapName}
              onCreated={(id) => {
                close()
                open('tactic', id)
              }}
            />
          )}
        </AddFormModal>
      </>
    )
  }

  if (tab === 'boards') {
    return <Button onClick={() => open('board', 'new')}>+ Nowa tablica</Button>
  }

  if (tab === 'materials') {
    return (
      <AddFormModal buttonLabel="+ Dodaj materiał" title="Dodaj materiał">
        {(close) => <AddMaterialForm onDone={close} />}
      </AddFormModal>
    )
  }

  return null
}
