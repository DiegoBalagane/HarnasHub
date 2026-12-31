import { memo } from 'react'
import { Link } from 'react-router-dom'
import { Card } from '../../../components/ui/Card'
import type { TrainingDemos } from '../../../services/modelApi'

/** How many pro demos the model has per map, with a link to where they are managed. */
export const DemoCounts = memo(function DemoCounts({ data }: { data: TrainingDemos }) {
  return (
    <Card className="flex flex-col gap-3">
      <h2 className="text-base font-semibold text-text">Demki pro w bazie: {data.demos.length}</h2>
      <ul className="grid grid-cols-2 gap-2 sm:grid-cols-4" aria-label="Demki na mapę">
        {data.maps.map(({ map, demos }) => (
          <li key={map} className="rounded-lg bg-surface-raised px-3 py-2 text-sm">
            <span className="text-text">
              {map} {demos} z {data.recommendedDemosPerMap}
            </span>
            <div className="mt-1 h-1 rounded bg-surface-card" aria-hidden="true">
              <div
                className="h-1 rounded bg-primary-500"
                style={{ width: `${Math.min(100, (demos / data.recommendedDemosPerMap) * 100)}%` }}
              />
            </div>
          </li>
        ))}
      </ul>
      <Link to="/admin?tab=pro-demos" className="text-sm text-primary-400 underline">
        Dodaj i usuwaj demki w zakładce „Demki pro”
      </Link>
    </Card>
  )
})
