import { memo, useRef, useState } from 'react'
import { RejectedFiles } from '../../../components/RejectedFiles'
import { Button } from '../../../components/ui/Button'
import { splitDemoFiles } from '../../../services/demoFile'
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
  const [rejected, setRejected] = useState<string[]>([])
  const [file, setFile] = useState<File | null>(null)
  const outcome = attachDemo.isSucceeded ? attachDemo.result : undefined

  function handleFile(event: React.ChangeEvent<HTMLInputElement>) {
    const file = event.target.files?.[0]
    event.target.value = ''
    if (!file) return
    const problems = splitDemoFiles([file]).rejected
    setRejected(problems)
    if (problems.length > 0) return
    setFile(file)
    attachDemo.start({ file, allowIncomplete: false })
  }

  return (
    <div className="flex min-w-0 flex-col items-start gap-2">
      <input
        ref={inputRef}
        type="file"
        accept=".dem"
        aria-label="Plik demki do meczu"
        className="hidden"
        onChange={handleFile}
      />
      <Button variant="secondary" disabled={attachDemo.isBusy} onClick={() => inputRef.current?.click()}>
        {attachDemo.isBusy ? 'Analiza demki w toku…' : label}
      </Button>
      <RejectedFiles rejected={rejected} />
      <JobProgress
        job={attachDemo.job}
        isStarting={attachDemo.isStarting}
        startingLabel="Wgrywanie demki…"
        uploadPercent={attachDemo.uploadPercent}
        error={attachDemo.error}
      />
      {attachDemo.error && file && !attachDemo.isBusy && (
        <Button
          size="sm"
          variant="secondary"
          onClick={() => attachDemo.start({ file, allowIncomplete: false })}
        >
          Spróbuj ponownie
        </Button>
      )}
      {outcome?.needsConfirmation && (
        <div className="flex flex-col items-start gap-2 text-sm">
          <p role="alert" className="text-warning-300">
            Ta demka urywa się przed końcem meczu (rund: {outcome.roundsCount}), więc nic nie zapisano.
            Najlepiej pobierz plik jeszcze raz.
          </p>
          {file && (
            <Button
              size="sm"
              variant="secondary"
              onClick={() => attachDemo.start({ file, allowIncomplete: true })}
            >
              Dołącz mimo to
            </Button>
          )}
        </div>
      )}
    </div>
  )
})
