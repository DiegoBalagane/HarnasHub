import { Textarea } from '../../../components/ui/Input'
import { Button } from '../../../components/ui/Button'
import { useState, type FormEvent } from 'react'
import { insightRatingsApi, type InsightRating } from '../../../services/insightRatingsApi'
import type { useInsightRatings } from '../hooks/useInsightRatings'
import { ImportanceSelect } from './ImportanceSelect'
import { useUnsavedWork } from '../../../components/useUnsavedWork'

interface MissedInsightsSectionProps {
  findings: InsightRating[]
  addMissed: ReturnType<typeof useInsightRatings>['addMissed']
  remove: ReturnType<typeof useInsightRatings>['remove']
  share: ReturnType<typeof useInsightRatings>['share']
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
export function MissedInsightsSection({ findings, addMissed, remove, share }: MissedInsightsSectionProps) {
  const [text, setText] = useState('')
  const [importance, setImportance] = useState<number | null>(null)
  const [exportError, setExportError] = useState<string | null>(null)
  useUnsavedWork(text.trim() !== '' || importance !== null)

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
    <div className="flex min-w-0 flex-col gap-2 rounded-xl bg-surface-card p-3">
      <h3 className="text-sm font-medium">Czego system nie zauważył</h3>
      <p className="text-xs text-text-subtle">
        Domyślnie widzi je tylko sztab. Wybrany wniosek możesz pokazać zawodnikom.
      </p>
      <ul className="flex flex-col gap-1 text-sm">
        {findings.map((finding) => (
          <li key={finding.id} className="flex min-w-0 flex-col">
            <span className="min-w-0 break-words">
              {finding.comment}
              {finding.importance && (
                <span className="ml-2 text-xs text-text-subtle">ważność {finding.importance}</span>
              )}
            </span>
            <span className="flex flex-wrap justify-end">
              <Button
                variant="ghost"
                type="button"
                aria-pressed={finding.isShared === true}
                disabled={share.isPending}
                onClick={() => share.mutate({ ratingId: finding.id, shared: !finding.isShared })}
              >
                {finding.isShared ? 'Ukryj przed zawodnikami' : 'Pokaż zawodnikom'}
              </Button>
              {finding.isMine && (
                <Button variant="ghost" type="button" onClick={() => remove.mutate(finding.id)}>
                  Usuń
                </Button>
              )}
            </span>
          </li>
        ))}
      </ul>
      <form onSubmit={submit} className="flex flex-col gap-2">
        <Textarea
          aria-label="Własny wniosek"
          placeholder="Dodaj własny wniosek"
          maxLength={1000}
          rows={2}
          value={text}
          onChange={(event) => setText(event.target.value)}
        />
        <div className="flex flex-wrap items-center gap-2">
          <ImportanceSelect value={importance} onChange={setImportance} />
          <Button variant="secondary" type="submit" disabled={!text.trim() || addMissed.isPending}>
            Dodaj wniosek
          </Button>
          <Button variant="ghost" type="button" onClick={exportAll}>
            Eksportuj oceny ze wszystkich meczów
          </Button>
        </div>
      </form>
      {exportError && <p className="text-sm text-danger-400">{exportError}</p>}
    </div>
  )
}
