import { useSearchParams } from 'react-router-dom'
import type { MapName } from '../../../services/nadesApi'
import { TacticEditor } from './TacticEditor'
import { TacticList } from './TacticList'

interface TacticsTabProps {
  /** Map picked on the Playbook page; undefined shows tactics of every map. */
  mapName?: MapName
}

/** Playbook "Taktyki" tab: the list, or the tactic named by the `tactic` query parameter. */
export function TacticsTab({ mapName }: TacticsTabProps) {
  const [searchParams, setSearchParams] = useSearchParams()
  const selectedId = searchParams.get('tactic')

  function select(tacticId: string | null) {
    const next = new URLSearchParams(searchParams)
    if (tacticId) next.set('tactic', tacticId)
    else next.delete('tactic')
    setSearchParams(next, { replace: tacticId === null })
  }

  if (selectedId) {
    return <TacticEditor key={selectedId} tacticId={selectedId} onClose={() => select(null)} />
  }

  return <TacticList onSelect={select} mapName={mapName} />
}
