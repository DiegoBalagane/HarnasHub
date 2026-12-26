import { Button } from '../../../../components/ui/Button'
import { RejectedFiles } from '../../../../components/RejectedFiles'
import { splitDemoFiles } from '../../../../services/demoFile'
import { useState } from 'react'
import { useModalGuard } from '../../../../components/ModalGuardContext'
import type { DemoNades } from '../../../../services/tacticsApi'
import { JobProgress } from '../../../jobs/components/JobProgress'
import { useExtractDemoNades } from '../../hooks/useDemoTacticImport'

interface DemoUploadStepProps {
  /** Called with every round's grenades once the demo has been parsed. */
  onExtracted: (demo: DemoNades) => void
}

/** Wizard step 1: pick a .dem file, upload it to storage and parse its grenades in the background (progress inline). */
export function DemoUploadStep({ onExtracted }: DemoUploadStepProps) {
  const [file, setFile] = useState<File | null>(null)
  const extract = useExtractDemoNades(onExtracted)
  const [rejected, setRejected] = useState<string[]>([])
  useModalGuard({ isBusy: extract.isBusy, isDirty: file !== null })

  function handleSubmit(event: React.FormEvent) {
    event.preventDefault()
    if (file) extract.start(file)
  }

  return (
    <form onSubmit={handleSubmit} className="flex flex-col gap-3">
      <p className="text-sm text-text-muted">
        Wgraj demkę (.dem) — po analizie wybierzesz rundę, stronę i granaty, które trafią do nowej taktyki.
      </p>

      <input
        type="file"
        accept=".dem"
        aria-label="Plik demki"
        onChange={(event) => {
          const split = splitDemoFiles(Array.from(event.target.files ?? []))
          setRejected(split.rejected)
          setFile(split.demos[0] ?? null)
        }}
        className="text-sm text-text-muted file:mr-3 file:rounded-lg file:border-0 file:bg-surface-raised file:px-3 file:py-2 file:text-text"
      />

      <RejectedFiles rejected={rejected} />

      <JobProgress
        job={extract.job}
        isStarting={extract.isStarting}
        startingLabel="Wgrywanie demki…"
        uploadPercent={extract.uploadPercent}
        error={extract.error}
      />

      <Button type="submit" disabled={!file || extract.isBusy}>
        {extract.isBusy ? 'Analiza…' : extract.error ? 'Spróbuj ponownie' : 'Analizuj demkę'}
      </Button>
    </form>
  )
}
