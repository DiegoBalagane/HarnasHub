import { Textarea } from '../../../components/ui/Input'
import { useEffect, useState, type FormEvent } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { FACEIT_LINK_SOURCE_MAX_LENGTH } from '../../../constants'
import { Button } from '../../../components/ui/Button'
import { useModalGuard } from '../../../components/ModalGuardContext'
import { JobProgress } from '../../jobs/components/JobProgress'
import { DemoUploadRow } from '../../opponentReport/components/DemoUploadRow'
import { useUploadOpponentDemos } from '../../opponentReport/hooks/useOpponentDemos'
import { useLinkOpponentFaceit } from '../../opponentReport/hooks/useOpponentReport'
import { opponentReportPath } from '../paths'
import { useFaceitLinkPreview } from '../hooks/useFaceitLinkPreview'
import { useOpponents } from '../hooks/useOpponents'
import { OpponentDemoPicker } from './OpponentDemoPicker'
import { OpponentNameInput } from './OpponentNameInput'

const inputClass =
  'w-full min-w-0 min-h-11 rounded-lg border border-control-border bg-surface-raised px-3 text-base text-text placeholder:text-text-muted lg:text-sm'

/** Props of {@link AddOpponentForm}. */
interface AddOpponentFormProps {
  /** Called when the user follows the "already exists" link, so the hosting modal can close. */
  onDone?: () => void
}

/** Coach/Manager-only form creating an opponent straight from its FACEIT source (team/room URL or nicknames) and/or
 * demo files: the link job and the demo uploads start with the typed name, then the user lands on that opponent's
 * report where the (slotted) link job progress keeps running. An opponent exists once it has data, so at least one of
 * the two is required. */
export function AddOpponentForm({ onDone }: AddOpponentFormProps) {
  const navigate = useNavigate()
  // null until the coach types or picks a name — until then the FACEIT suggestion fills the field.
  const [typedName, setName] = useState<string | null>(null)
  const [source, setSource] = useState('')
  const preview = useFaceitLinkPreview(source.trim())
  const suggestions = preview.data?.names ?? []
  const name = typedName ?? (suggestions.length === 1 ? suggestions[0] : '')
  const [files, setFiles] = useState<File[]>([])
  const [submitted, setSubmitted] = useState(false)
  const { data: opponents } = useOpponents()
  const linkJob = useLinkOpponentFaceit(name)
  const uploads = useUploadOpponentDemos(name)

  const trimmedName = name.trim()
  const trimmedSource = source.trim()
  const existing = opponents?.find((o) => o.name.trim().toLowerCase() === trimmedName.toLowerCase())
  const wantsLink = trimmedSource !== ''
  const wantsDemos = files.length > 0

  // Link: accepted once its job exists (it then keeps running in the background slot); demos: uploaded and analysed.
  const linkSettled = !wantsLink || linkJob.job !== undefined || Boolean(linkJob.error)
  const demosSettled =
    !wantsDemos ||
    (!uploads.busy &&
      uploads.items.length > 0 &&
      uploads.items.every((item) => item.status === 'done' || item.status === 'error'))
  const hasProblem = Boolean(linkJob.error) || uploads.items.some((item) => item.status === 'error')
  const isFinished = submitted && linkSettled && demosSettled

  useModalGuard({
    isBusy: submitted && !isFinished,
    isDirty: !submitted && (trimmedName !== '' || trimmedSource !== '' || wantsDemos),
  })

  useEffect(() => {
    if (isFinished && !hasProblem) navigate(opponentReportPath(trimmedName))
  }, [isFinished, hasProblem, navigate, trimmedName])

  function handleSubmit(event: FormEvent) {
    event.preventDefault()
    setSubmitted(true)
    if (wantsLink) linkJob.start(trimmedSource)
    if (wantsDemos) void uploads.upload(files)
  }

  const canSubmit = trimmedName !== '' && (wantsLink || wantsDemos) && !submitted

  return (
    <form onSubmit={handleSubmit} className="flex w-full min-w-0 flex-col gap-4">
      <div className="flex flex-col gap-1">
        <label htmlFor="new-opponent-faceit" className="text-sm font-medium">
          Link FACEIT albo nicki (opcjonalnie)
        </label>
        <Textarea
          aria-label="Link do drużyny, link do pokoju meczu albo nicki: nick1, nick2, nick3"
          id="new-opponent-faceit"
          value={source}
          onChange={(event) => setSource(event.target.value)}
          rows={2}
          maxLength={FACEIT_LINK_SOURCE_MAX_LENGTH}
          disabled={submitted}
          placeholder="Link do drużyny, link do pokoju meczu albo nicki: nick1, nick2, nick3"
        />
        {preview.isFetching && <p className="text-xs text-text-muted">Sprawdzam nazwę na FACEIT…</p>}
        {preview.isError && (
          <p className="text-xs text-warning-300">Nie udało się pobrać nazwy z FACEIT — wpisz ją ręcznie.</p>
        )}
        {suggestions.length > 1 && !submitted && (
          <div className="flex flex-wrap items-center gap-2 text-xs text-text-muted">
            Kto jest rywalem?
            {suggestions.map((suggestion) => (
              <Button key={suggestion} variant="secondary" size="sm" onClick={() => setName(suggestion)}>
                {suggestion}
              </Button>
            ))}
          </div>
        )}
      </div>

      <div className="flex flex-col gap-1">
        <label htmlFor="new-opponent-name" className="text-sm font-medium">
          Nazwa rywala
        </label>
        <OpponentNameInput
          id="new-opponent-name"
          required
          value={name}
          onChange={setName}
          className={inputClass}
          disabled={submitted}
        />
        {existing && !submitted && (
          <p className="text-xs text-warning-300">
            Rywal „{existing.name}" już istnieje — dane zostaną do niego dodane.{' '}
            <Link
              to={opponentReportPath(existing.name)}
              onClick={onDone}
              className="underline hover:text-white"
            >
              Przejdź do raportu
            </Link>
          </p>
        )}
      </div>

      <div className="flex flex-col gap-2">
        <span className="text-sm font-medium">Demki (opcjonalnie)</span>
        {!submitted && <OpponentDemoPicker files={files} onChange={setFiles} />}
        {submitted && uploads.items.length > 0 && (
          <ul className="flex flex-col gap-1 text-sm">
            {uploads.items.map((item) => (
              <DemoUploadRow key={item.id} item={item} onDone={uploads.complete} onFailed={uploads.fail} />
            ))}
          </ul>
        )}
      </div>

      {submitted && wantsLink && (
        <JobProgress job={linkJob.job} isStarting={linkJob.isStarting} error={linkJob.error} />
      )}

      {!submitted && !wantsLink && !wantsDemos && (
        <p className={`text-xs ${trimmedName ? 'text-warning-300' : 'text-text-subtle'}`}>
          {trimmedName && 'Sama nazwa nie wystarczy. '}
          Podaj FACEIT lub dodaj demkę — rywal pojawia się na liście, gdy ma jakieś dane. Samą notatkę dodasz
          z profilu rywala.
        </p>
      )}

      <div className="flex flex-wrap gap-3">
        <Button type="submit" disabled={!canSubmit}>
          {submitted && !isFinished ? 'Dodawanie…' : 'Dodaj'}
        </Button>
        {isFinished && hasProblem && (
          <Button variant="secondary" onClick={() => navigate(opponentReportPath(trimmedName))}>
            Przejdź do raportu
          </Button>
        )}
      </div>
    </form>
  )
}
