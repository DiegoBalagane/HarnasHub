import { memo, useRef } from 'react'
import { Button } from '../../../components/ui/Button'
import { JobProgress } from '../../jobs/components/JobProgress'
import { useAttachDemo } from '../hooks/useMatchAnalysis'

interface AttachDemoButtonProps {
  matchResultId: string
  /** Label shown on the button — "Dołącz demkę" for a match without a timeline, "Podmień demkę" otherwise. */
  label?: string
}

/** Lets a coach pick a .dem file, uploads it straight to object storage and attaches it as the match's timeline in the
 * background, showing the analysis progress inline. */
export const AttachDemoButton = memo(function AttachDemoButton({
  matchResultId,
  label = 'Dołącz demkę',
}: AttachDemoButtonProps) {
  const inputRef = useRef<HTMLInputElement>(null)
  const attachDemo = useAttachDemo(matchResultId)

  function handleFile(event: React.ChangeEvent<HTMLInputElement>) {
    const file = event.target.files?.[0]
    event.target.value = ''
    if (file) attachDemo.start(file)
  }

  return (
    <div className="flex min-w-0 flex-col items-start gap-2">
      <input ref={inputRef} type="file" accept=".dem" className="hidden" onChange={handleFile} />
      <Button variant="secondary" disabled={attachDemo.isBusy} onClick={() => inputRef.current?.click()}>
        {attachDemo.isBusy ? 'Analiza demki w toku…' : label}
      </Button>
      <JobProgress
        job={attachDemo.job}
        isStarting={attachDemo.isStarting}
        startingLabel="Wgrywanie demki…"
        uploadPercent={attachDemo.uploadPercent}
        error={attachDemo.error}
      />
      {attachDemo.isSucceeded && attachDemo.result && !attachDemo.result.ourTeamResolved && (
        <p className="text-sm text-warning-300">
          Oś czasu zapisana, ale nie rozpoznano naszej drużyny. Przypisz graczy z demki w zakładce „Przegląd”
          i podmień demkę.
        </p>
      )}
    </div>
  )
})
