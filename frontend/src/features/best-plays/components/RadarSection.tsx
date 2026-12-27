import { useId, type ReactNode } from 'react'
import type { MapName } from '../../../services/nadesApi'
import type { DemoNade } from '../../../services/tacticsApi'
import { DemoNadeRadarPreview } from '../../tactics/components/import/DemoNadeRadarPreview'

/** Props of {@link RadarSection}. */
interface RadarSectionProps {
  title: string
  mapName: MapName
  grenades: DemoNade[]
  highlighted: ReadonlySet<number>
  positions?: readonly { x: number; y: number }[]
  legend: string
  shortage: string | null
  /** The result cards; call `reveal` after changing what the radar shows. */
  children: (reveal: () => void) => ReactNode
}

/** One results section: the radar above the cards on a phone, beside them (and sticky) on a desktop. */
export function RadarSection({
  title,
  mapName,
  grenades,
  highlighted,
  positions,
  legend,
  shortage,
  children,
}: RadarSectionProps) {
  const radarId = useId()
  const reveal = () => document.getElementById(radarId)?.scrollIntoView?.({ block: 'nearest' })

  return (
    <section aria-label={title} className="flex w-full flex-col gap-3">
      <h2 className="text-lg font-semibold">{title}</h2>
      {shortage && (
        <p role="status" className="rounded-lg bg-warning-500/15 px-3 py-2 text-sm text-warning-300">
          {shortage}
        </p>
      )}
      {grenades.length > 0 && (
        <div className="grid items-start gap-3 lg:grid-cols-2">
          <div id={radarId} className="flex max-w-xl flex-col gap-1 lg:sticky lg:top-4">
            <DemoNadeRadarPreview
              mapName={mapName}
              grenades={grenades}
              selectedIds={highlighted}
              positions={positions}
            />
            <p className="text-xs text-text-muted">{legend}</p>
          </div>
          <ul className="flex min-w-0 flex-col gap-3">{children(reveal)}</ul>
        </div>
      )}
    </section>
  )
}
