import { memo, useMemo } from 'react'
import type { OpponentDemos } from '../../../services/opponentDemosApi'
import type { FormGame } from '../../../services/opponentReportApi'
import { DemoUploadPanel } from './DemoUploadPanel'
import { FaceitMatchLinks } from './FaceitMatchLinks'

interface AddDemosPanelProps {
  opponentName: string
  demos: OpponentDemos
  /** Their latest FACEIT team matches, offered as room links for manual demo downloads. */
  recentGames?: FormGame[]
  /** Open from the start, e.g. when there is no demo yet. */
  defaultOpen?: boolean
}

/** The one collapsible place to add demos (coach/manager); it stays mounted, so uploads keep running when closed. */
export const AddDemosPanel = memo(function AddDemosPanel({
  opponentName,
  demos,
  recentGames = [],
  defaultOpen = false,
}: AddDemosPanelProps) {
  const analysedMatchIds = useMemo(
    () => new Set(demos.demos.flatMap((demo) => (demo.faceitMatchId ? [demo.faceitMatchId] : []))),
    [demos.demos],
  )

  if (!demos.storageConfigured) {
    return (
      <p className="text-sm text-text-muted">
        Magazyn plików nie jest skonfigurowany — wgrywanie demek jest niedostępne.
      </p>
    )
  }

  return (
    <details open={defaultOpen || undefined} className="rounded-xl border border-surface-border p-3">
      <summary className="flex min-h-11 cursor-pointer items-center text-base font-medium">
        Dodaj demki
      </summary>
      <div className="flex min-w-0 flex-col gap-3 pt-2">
        <DemoUploadPanel opponentName={opponentName} autoDownloadAvailable={demos.autoDownloadAvailable} />
        {!demos.autoDownloadAvailable && (
          <FaceitMatchLinks games={recentGames} analysedMatchIds={analysedMatchIds} />
        )}
      </div>
    </details>
  )
})
