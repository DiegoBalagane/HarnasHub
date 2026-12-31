import { memo } from 'react'
import { Badge, type BadgeTone } from '../../../components/ui/Badge'
import { Card } from '../../../components/ui/Card'
import { SectionError, SectionLoading } from '../../../components/ui/SectionStates'
import type { ProCoverage as Coverage, ProMapCoverage } from '../../../services/proDemosApi'
import { demoCountText } from '../../match-analysis/labels'
import { useProCoverage } from '../hooks/useProDemos'

const statusBadges: Record<ProMapCoverage['status'], { tone: BadgeTone; text: string }> = {
  None: { tone: 'danger', text: 'Brak' },
  Few: { tone: 'warning', text: 'Mało' },
  Enough: { tone: 'info', text: 'Wystarczy' },
  Good: { tone: 'success', text: 'Dobrze' },
}

function advice({ demos, demosNeeded, seriesNeeded, series }: ProMapCoverage, goal: number): string {
  const lines = []
  if (demosNeeded > 0) lines.push(`Wgraj jeszcze ${demosNeeded}, żeby porównywać z tą mapą.`)
  else if (demos < goal) lines.push(`Porównujemy z tą mapą. Do celu brakuje: ${demoCountText(goal - demos)}.`)
  else lines.push('Porównujemy z tą mapą.')
  if (demos > 0 && seriesNeeded > 0) {
    lines.push(`Liczba różnych serii w tych demkach: ${series}. Dodaj mecze innych drużyn.`)
  }
  return lines.join(' ')
}

function Rows({ data }: { data: Coverage }) {
  const total = data.maps.reduce((sum, map) => sum + map.demos, 0)

  return (
    <>
      {data.pendingDemos > 0 && (
        <p role="status" className="text-sm text-warning-300">
          Przeliczam {data.pendingDemos} z {demoCountText(total)}.
        </p>
      )}
      <ul className="flex flex-col divide-y divide-surface-raised" aria-label="Demki pro na mapę">
        {data.maps.map((map) => (
          <li key={map.map} className="py-2 text-sm">
            <p className="flex flex-wrap items-center gap-2 text-text">
              <span className="font-medium">{map.map}</span>
              <span>
                {map.demos} z {data.goal} demek
              </span>
              <Badge tone={statusBadges[map.status].tone}>{statusBadges[map.status].text}</Badge>
            </p>
            <p className="text-text-muted">{advice(map, data.goal)}</p>
          </li>
        ))}
      </ul>
    </>
  )
}

/** Which maps still need pro demos before we can be compared on them, the gaps first. */
export const ProCoverage = memo(function ProCoverage() {
  const { data, isPending, isError } = useProCoverage()

  return (
    <Card className="flex flex-col gap-3">
      <h2 className="text-base font-semibold text-text">Co wgrać</h2>
      <p className="text-sm text-text-muted">
        Zacznij od map, które gracie, i bierz mecze różnych drużyn. Gdy z mapy jest za mało demek, porównujemy
        ze wszystkimi mapami razem.
      </p>
      {isPending && <SectionLoading label="Sprawdzam mapy…" compact />}
      {isError && <SectionError message="Nie udało się sprawdzić, czego brakuje na mapach." compact />}
      {data && <Rows data={data} />}
    </Card>
  )
})
