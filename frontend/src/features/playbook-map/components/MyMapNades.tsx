import { Link } from 'react-router-dom'
import type { MapName } from '../../../services/nadesApi'
import { NadeSkillBar } from '../../nades/components/NadeSkillBar'
import type { MapNade } from '../myMapTasks'

/** The grenades my tasks on this map need, with "Umiem / Ćwiczę"; the title opens the grenade in the library. */
export function MyMapNades({ mapName, nades }: { mapName: MapName; nades: MapNade[] }) {
  return (
    <div className="flex flex-col gap-2">
      <h3 className="text-sm font-medium text-text-muted">Twoje granaty</h3>
      <ul aria-label="Twoje granaty" className="flex flex-col gap-2">
        {nades.map((nade) => (
          <li key={nade.id} className="rounded-xl bg-surface-card px-3 py-2">
            <Link
              to={`/playbook?${new URLSearchParams({ tab: 'nades', map: mapName, q: nade.title })}`}
              className="flex min-h-11 items-center text-sm font-medium break-words hover:underline"
            >
              {nade.title}
            </Link>
            <NadeSkillBar nadeId={nade.id} />
          </li>
        ))}
      </ul>
    </div>
  )
}
