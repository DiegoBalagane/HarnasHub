import { Link } from 'react-router-dom'
import { Card } from '../../components/ui/Card'
import { buttonBase, variantClasses } from '../../components/ui/buttonStyles'
import { useGamePlan } from '../game-plan/hooks/useGamePlan'
import { useEventVeto } from '../veto/hooks/useVeto'

interface MapTasksCardProps {
  eventId: string
  /** Only a match with an opponent has a veto. */
  opponent: string | null
}

/** One button per map of the match, straight to "Twoje zadania": the maps picked in the veto, or without a veto those
 * of the plan's tactics. Nothing is shown when neither says which maps are played. */
export function MapTasksCard({ eventId, opponent }: MapTasksCardProps) {
  const veto = useEventVeto(eventId, opponent !== null)
  const plan = useGamePlan(eventId)

  // Waits for the veto, so the buttons of the plan are not swapped for others a moment later.
  if (veto.isLoading) return null

  const picked = (veto.data ?? []).filter((step) => step.action !== 'Ban').map((step) => step.mapName)
  const planned = (plan.data?.tactics ?? []).map((tactic) => tactic.mapName)
  const maps = [...new Set(picked.length > 0 ? picked : planned)]

  if (maps.length === 0) return null

  return (
    <Card>
      <h2 className="font-semibold">Twoje zadania na mapach</h2>
      <ul className="mt-2 flex flex-wrap gap-2">
        {maps.map((map) => (
          <li key={map}>
            <Link
              to={`/playbook?tab=overview&map=${map}`}
              className={`${buttonBase} ${variantClasses.secondary} min-h-11 px-4 text-sm`}
            >
              {map}
            </Link>
          </li>
        ))}
      </ul>
    </Card>
  )
}
