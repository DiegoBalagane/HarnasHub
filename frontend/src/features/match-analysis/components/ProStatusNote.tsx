import { memo } from 'react'
import { Link } from 'react-router-dom'
import type { ProStatus } from '../../../services/matchAnalysisApi'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { demoCountText } from '../labels'

interface ProStatusNoteProps {
  /** Missing when the server does not say; then nothing is shown. */
  status: ProStatus | null | undefined
  mapName: string | null | undefined
  /** One match or the statistics of a map. */
  scope: 'match' | 'map'
  /** Something came out better or worse than pro. */
  hasVerdict: boolean
}

/** Says what the numbers are compared with, and which pro demos are missing. */
export const ProStatusNote = memo(function ProStatusNote({
  status,
  mapName,
  scope,
  hasVerdict,
}: ProStatusNoteProps) {
  const isManager = useAuthStore((state) => state.role === 'Manager')

  if (!status) {
    return null
  }

  const map = mapName ?? 'tej mapy'
  const upload = isManager && (
    <Link to="/admin?tab=pro-demos" className="inline-flex min-h-11 items-center text-primary-400 underline">
      Wgraj demki pro
    </Link>
  )

  if (status.status === 'None') {
    return (
      <div className="rounded-xl bg-surface-card p-3 text-sm text-text-muted">
        <p>
          Nie mamy jeszcze z czym porównać {scope === 'match' ? 'tego meczu' : 'tej mapy'}: za mało demek pro.
        </p>
        <p>
          Potrzeba co najmniej 5 demek od różnych drużyn, a do porównania z samą mapą {map} —{' '}
          {demoCountText(status.demosNeeded)} więcej z tej mapy.
        </p>
        {upload}
      </div>
    )
  }

  return (
    <div className="flex flex-col gap-1 text-sm text-text-muted">
      {scope === 'match' && (
        <p>To jeden mecz, więc traktuj to jako wskazówkę. Pewniejszy obraz jest w statystykach mapy.</p>
      )}
      {status.status === 'AllMaps' && (
        <p>
          Porównanie ze wszystkimi mapami, bo z {map} mamy {demoCountText(status.mapDemos, true)}.
          {status.demosNeeded > 0 && ` Brakuje jeszcze: ${demoCountText(status.demosNeeded)}.`}
        </p>
      )}
      {status.status === 'AllMaps' && upload}
      {!hasVerdict && (
        <p>{scope === 'match' ? 'W tym meczu' : 'Na tej mapie'} nic wyraźnie nie odstaje od pro.</p>
      )}
    </div>
  )
})
