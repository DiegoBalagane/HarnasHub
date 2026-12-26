import { memo, useRef, useState } from 'react'
import { OPPONENT_DEMO_DOWNLOAD } from '../../../constants'
import type { MapName } from '../../../services/nadesApi'
import { RejectedFiles } from '../../../components/RejectedFiles'
import { Button } from '../../../components/ui/Button'
import { splitDemoFiles } from '../../../services/demoFile'
import { JobProgress } from '../../jobs/components/JobProgress'
import { mapNames } from '../../nades/labels'
import { useFaceitDemoDownload, useUploadOpponentDemos } from '../hooks/useOpponentDemos'
import { DemoUploadRow } from './DemoUploadRow'

interface DemoUploadPanelProps {
  opponentName: string
  /** Whether the FACEIT Downloads API path is available (token, API key and link all present). */
  autoDownloadAvailable: boolean
}

/** Multi-file .dem upload with per-file upload and analysis progress, plus the automatic FACEIT download (a background
 * job with its own progress) when it is configured. */
export const DemoUploadPanel = memo(function DemoUploadPanel({
  opponentName,
  autoDownloadAvailable,
}: DemoUploadPanelProps) {
  const inputRef = useRef<HTMLInputElement>(null)
  const { items, busy, upload, retry, complete, fail } = useUploadOpponentDemos(opponentName)
  const download = useFaceitDemoDownload(opponentName)
  const [maps, setMaps] = useState<MapName[]>([])
  const [rejected, setRejected] = useState<string[]>([])
  const [count, setCount] = useState<number>(OPPONENT_DEMO_DOWNLOAD.defaultCount)

  function send(files: File[]) {
    if (busy) {
      setRejected(files.map((file) => `${file.name}: trwa jeszcze poprzednie wgrywanie, dodaj po jego końcu`))
      return
    }
    const picked = splitDemoFiles(files)
    setRejected(picked.rejected)
    if (picked.demos.length > 0) void upload(picked.demos)
  }

  function handleFiles(event: React.ChangeEvent<HTMLInputElement>) {
    const files = Array.from(event.target.files ?? [])
    event.target.value = ''
    send(files)
  }

  function toggleMap(map: MapName) {
    setMaps((current) => (current.includes(map) ? current.filter((m) => m !== map) : [...current, map]))
  }

  return (
    <div className="flex min-w-0 flex-col gap-3">
      <div
        onDragOver={(event) => event.preventDefault()}
        onDrop={(event) => {
          event.preventDefault()
          send(Array.from(event.dataTransfer.files))
        }}
        className="flex flex-col items-start gap-2 rounded-xl border border-dashed border-control-border p-4"
      >
        <input ref={inputRef} type="file" accept=".dem" multiple className="hidden" onChange={handleFiles} />
        <Button variant="secondary" disabled={busy} onClick={() => inputRef.current?.click()}>
          {busy ? 'Trwa wgrywanie…' : 'Wgraj demki ręcznie'}
        </Button>
        <span className="text-xs text-text-subtle">
          Można też upuścić tu kilka plików. Ich mecze z FACEIT albo nasze mecze przeciw nim. Oryginalna nazwa
          pliku z FACEIT pozwala rozpoznać mecz i stronę rywala.
        </span>
      </div>

      <RejectedFiles rejected={rejected} />

      {items.length > 0 && (
        <ul className="flex flex-col gap-1 text-sm">
          {items.map((item) => (
            <DemoUploadRow
              key={item.id}
              item={item}
              onDone={complete}
              onFailed={fail}
              onRetry={busy ? undefined : retry}
            />
          ))}
        </ul>
      )}

      {autoDownloadAvailable && (
        <div className="flex min-w-0 flex-col gap-2 rounded-xl bg-surface-card p-3">
          <span className="text-sm font-medium">Pobierz z FACEIT (ostatnie mecze drużynowe)</span>
          <details>
            <summary className="flex min-h-11 cursor-pointer items-center text-sm text-text-muted">
              Więcej opcji
            </summary>
            <div className="flex flex-col gap-2 pt-1">
              <div className="flex flex-wrap gap-2">
                {mapNames.map((map) => (
                  <label key={map} className="flex min-h-11 items-center gap-2 text-sm text-text-muted">
                    <input
                      type="checkbox"
                      className="h-5 w-5 accent-primary-500"
                      checked={maps.includes(map)}
                      onChange={() => toggleMap(map)}
                    />
                    {map}
                  </label>
                ))}
              </div>
              <div className="flex flex-wrap items-center gap-2 text-sm">
                <label className="text-text-muted" htmlFor="faceit-demo-count">
                  Liczba demek
                </label>
                <input
                  id="faceit-demo-count"
                  type="number"
                  min={1}
                  max={OPPONENT_DEMO_DOWNLOAD.maxCount}
                  value={count}
                  onChange={(event) => setCount(Number(event.target.value))}
                  className="min-h-11 w-20 rounded-lg border border-control-border bg-surface-raised px-2 text-base lg:text-sm"
                />
              </div>
            </div>
          </details>
          <div className="flex text-sm">
            <Button
              variant="secondary"
              disabled={download.isBusy}
              onClick={() => download.start({ maps, count })}
            >
              {download.isBusy ? 'Pobieranie i analiza…' : 'Pobierz automatycznie'}
            </Button>
          </div>
          <JobProgress job={download.job} isStarting={download.isStarting} error={download.error} />
          {download.isSucceeded && download.result && (
            <p className="text-sm text-text-muted">
              Przeanalizowano {download.result.analysed} z {download.result.candidates} meczów
              {download.result.failed > 0 && ` (${download.result.failed} bez demki lub z błędem)`}.
            </p>
          )}
        </div>
      )}
    </div>
  )
})
