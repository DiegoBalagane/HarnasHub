import { useSearchParams } from 'react-router-dom'
import { SegmentedControl } from '../../../components/ui/SegmentedControl'
import { MyTacticTasks } from './MyTacticTasks'
import type { MapName } from '../../../services/nadesApi'
import { TacticEditor } from './TacticEditor'
import { TacticList } from './TacticList'

const views = [
  { id: 'all', label: 'Wszystkie' },
  { id: 'mine', label: 'Moje zadania' },
] as const

interface TacticsTabProps {
  /** Map picked on the Playbook page; undefined shows tactics of every map. */
  mapName?: MapName
}

/** Playbook "Taktyki" tab: the list, or the tactic named by the `tactic` query parameter, at the moment in `step`
 * (counted from 1). */
export function TacticsTab({ mapName }: TacticsTabProps) {
  const [searchParams, setSearchParams] = useSearchParams()
  const selectedId = searchParams.get('tactic')

  function select(tacticId: string | null, step?: number | null) {
    const next = new URLSearchParams(searchParams)
    if (tacticId) next.set('tactic', tacticId)
    else next.delete('tactic')
    if (step) next.set('step', String(step))
    else next.delete('step')
    setSearchParams(next, { replace: tacticId === null })
  }

  function showStep(index: number) {
    const next = new URLSearchParams(searchParams)
    next.set('step', String(index + 1))
    setSearchParams(next, { replace: true })
  }

  if (selectedId) {
    return (
      <TacticEditor
        key={selectedId}
        tacticId={selectedId}
        stepIndex={(Number(searchParams.get('step')) || 1) - 1}
        onStepChange={showStep}
        onClose={() => select(null)}
      />
    )
  }

  const isMine = searchParams.get('mine') === '1'

  return (
    <>
      <SegmentedControl
        label="Widok taktyk"
        options={views}
        value={isMine ? 'mine' : 'all'}
        onChange={(view) => {
          const next = new URLSearchParams(searchParams)
          if (view === 'mine') next.set('mine', '1')
          else next.delete('mine')
          setSearchParams(next, { replace: true })
        }}
      />
      {isMine ? (
        <MyTacticTasks onSelect={select} mapName={mapName} />
      ) : (
        <TacticList onSelect={select} mapName={mapName} />
      )}
    </>
  )
}
