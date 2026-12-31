import { useSearchParams } from 'react-router-dom'
import { SegmentedControl } from '../../../components/ui/SegmentedControl'
import { AnalysisBoardsSection } from '../../analysis-boards/components/AnalysisBoardsSection'
import { MyTacticTasks } from './MyTacticTasks'
import type { MapName } from '../../../services/nadesApi'
import { TacticEditor } from './TacticEditor'
import { TacticList } from './TacticList'

const views = [
  { id: 'all', label: 'Wszystkie' },
  { id: 'mine', label: 'Moja rola' },
  { id: 'boards', label: 'Tablice' },
] as const

interface TacticsTabProps {
  /** Map picked on the Playbook page; undefined shows tactics of every map. */
  mapName?: MapName
  /** The address asks for the tactic boards (`tab=boards`). */
  showBoards?: boolean
}

/** Playbook "Taktyki" tab: the list, my role or the tactic boards; or the tactic named by the `tactic` query parameter,
 * at the moment in `step` (counted from 1). */
export function TacticsTab({ mapName, showBoards = false }: TacticsTabProps) {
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

  if (selectedId && !showBoards) {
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
  const view = showBoards ? 'boards' : isMine ? 'mine' : 'all'

  return (
    <>
      <SegmentedControl
        label="Widok taktyk"
        options={views}
        value={view}
        onChange={(next) => {
          const params = new URLSearchParams(searchParams)
          params.set('tab', next === 'boards' ? 'boards' : 'tactics')
          if (next === 'mine') params.set('mine', '1')
          else params.delete('mine')
          if (next !== 'boards') params.delete('board')
          setSearchParams(params, { replace: true })
        }}
      />
      {view === 'boards' && <AnalysisBoardsSection mapName={mapName} />}
      {view === 'mine' && <MyTacticTasks onSelect={select} mapName={mapName} />}
      {view === 'all' && <TacticList onSelect={select} mapName={mapName} />}
    </>
  )
}
