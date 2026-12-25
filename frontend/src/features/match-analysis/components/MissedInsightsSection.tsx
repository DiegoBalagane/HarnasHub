import { useState, type FormEvent } from 'react'
import { insightRatingsApi, type InsightRating } from '../../../services/insightRatingsApi'
import type { useInsightRatings } from '../hooks/useInsightRatings'
import { ImportanceSelect } from './ImportanceSelect'

interface MissedInsightsSectionProps {
  findings: InsightRating[]
  addMissed: ReturnType<typeof useInsightRatings>['addMissed']
  remove: ReturnType<typeof useInsightRatings>['remove']
}

async function downloadTestSet() {
  const data = await insightRatingsApi.exportAll()
  const url = URL.createObjectURL(new Blob([JSON.stringify(data, null, 2)], { type: 'application/json' }))
  const link = document.createElement('a')
  link.href = url
  link.download = 'insight-test-set.json'
  link.click()
  URL.revokeObjectURL(url)
}

/** Findings the rules missed: list, add form and the anonymised export of all ratings. */
export function MissedInsightsSection({ findings, addMissed, remove }: MissedInsightsSectionProps) {
  const [text, setText] = useState('')
  const [importance, setImportance] = useState<number | null>(null)
  const [exportError, setExportError] = useState<string | null>(null)

  const submit = (event: FormEvent) => {
    event.preventDefault()
    addMissed.mutate(
      { text: text.trim(), importance },
      {
        onSuccess: () => {
          setText('')
          setImportance(null)
        },
      },
    )
  }

  const exportAll = () => {
    setExportError(null)
    downloadTestSet().catch((error: Error) => setExportError(error.message))
  }

  return (
    <div className="flex flex-col gap-2 rounded-md border border-surface-border p-3">
      <h3 className="text-sm font-medium">Czego system nie zauważył</h3>
      <ul className="flex flex-col gap-1 text-sm">
        {findings.map((finding) => (
          <li key={finding.id} className="flex items-start justify-between gap-2">
            <span>
              {finding.comment}
              {finding.importance && (
                <span className="ml-2 text-xs text-text-subtle">ważność {finding.importance}</span>
              )}
            </span>
            {finding.isMine && (
              <button
                type="button"
                onClick={() => remove.mutate(finding.id)}
                className="text-xs text-text-subtle hover:text-danger-400"
              >
                Usuń
              </button>
            )}
          </li>
        ))}
      </ul>
      <form onSubmit={submit} className="flex flex-col gap-2">
        <textarea
          aria-label="Własny wniosek"
          placeholder="Dodaj własny wniosek"
          maxLength={1000}
          rows={2}
          value={text}
          onChange={(event) => setText(event.target.value)}
          className="rounded-md border border-surface-border bg-surface-card px-2 py-1 text-sm"
        />
        <div className="flex flex-wrap items-center gap-2">
          <ImportanceSelect value={importance} onChange={setImportance} />
          <button
            type="submit"
            disabled={!text.trim() || addMissed.isPending}
            className="rounded-md border border-surface-border px-2 py-1 text-xs disabled:opacity-40"
          >
            Dodaj wniosek
          </button>
          <button type="button" onClick={exportAll} className="ml-auto text-xs text-text-muted underline">
            Eksportuj oceny ze wszystkich meczów
          </button>
        </div>
      </form>
      {exportError && <p className="text-sm text-danger-400">{exportError}</p>}
    </div>
  )
}
