import { Textarea } from '../../../components/ui/Input'
import { useState, type FormEvent } from 'react'
import { FACEIT_LINK_SOURCE_MAX_LENGTH } from '../../../constants'
import type { OpponentFaceitLink } from '../../../services/opponentReportApi'
import { Button } from '../../../components/ui/Button'
import { JobProgress } from '../../jobs/components/JobProgress'
import { useLinkOpponentFaceit } from '../hooks/useOpponentReport'
import { useUnsavedWork } from '../../../components/useUnsavedWork'

/** Props of {@link FaceitLinkForm}. */
interface FaceitLinkFormProps {
  opponentName: string
  link: OpponentFaceitLink | null
}

/** Paste box linking the opponent to FACEIT (a team URL, a match room URL or a list of nicknames); linking and the first
 * data sync run as one background job whose progress is shown inline. */
export function FaceitLinkForm({ opponentName, link }: FaceitLinkFormProps) {
  const [source, setSource] = useState('')
  const [isOpen, setIsOpen] = useState(link === null)
  const linkJob = useLinkOpponentFaceit(opponentName)
  useUnsavedWork(source.trim() !== '' && !linkJob.isBusy && !linkJob.isSucceeded)

  const handleSubmit = (event: FormEvent) => {
    event.preventDefault()
    linkJob.start(source.trim())
  }

  // A running link (also one started before the page was left and re-opened) keeps the form open to show its progress.
  if ((!isOpen && !linkJob.isBusy) || linkJob.isSucceeded) {
    return (
      <Button
        variant="ghost"
        className="self-start"
        onClick={() => {
          linkJob.reset()
          setSource('')
          setIsOpen(true)
        }}
      >
        Zmień powiązanie z FACEIT
      </Button>
    )
  }

  return (
    <form onSubmit={handleSubmit} className="flex min-w-0 flex-col gap-2 rounded-xl bg-surface-card p-4">
      <label htmlFor="faceit-source" className="text-sm font-medium">
        Połącz z FACEIT
      </label>
      <p className="text-xs text-text-subtle">
        Wklej link do drużyny (faceit.com/…/teams/…), link do pokoju meczu, w którym grali
        (faceit.com/…/room/…), albo nicki graczy oddzielone przecinkami.
      </p>
      <Textarea
        aria-label="https://www.faceit.com/pl/teams/… lub nick1, nick2, nick3"
        id="faceit-source"
        value={source}
        onChange={(event) => setSource(event.target.value)}
        rows={2}
        maxLength={FACEIT_LINK_SOURCE_MAX_LENGTH}
        disabled={linkJob.isBusy}
        placeholder="https://www.faceit.com/pl/teams/… lub nick1, nick2, nick3"
      />
      <JobProgress job={linkJob.job} isStarting={linkJob.isStarting} error={linkJob.error} />
      <div className="flex gap-2">
        <Button type="submit" disabled={source.trim() === '' || linkJob.isBusy}>
          {linkJob.isBusy ? 'Łączenie…' : 'Połącz'}
        </Button>
        {link && !linkJob.isBusy && (
          <Button variant="ghost" onClick={() => setIsOpen(false)}>
            Anuluj
          </Button>
        )}
      </div>
    </form>
  )
}
