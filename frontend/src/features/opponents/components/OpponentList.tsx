import { memo, useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import type { OpponentSummary } from '../../../services/opponentsApi'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { useOpponents, useOpponentsWithHidden } from '../hooks/useOpponents'
import { opponentProfilePath } from '../paths'
import { OpponentActionsMenu } from './OpponentActionsMenu'
import { RecordBadge } from './RecordBadge'
import { EmptyState } from '../../../components/ui/EmptyState'
import { Input } from '../../../components/ui/Input'
import { Checkbox } from '../../../components/ui/Toggle'
import { SectionLoading, SectionError } from '../../../components/ui/SectionStates'

const dateFormatter = new Intl.DateTimeFormat('pl-PL', { dateStyle: 'medium' })
const dateTimeFormatter = new Intl.DateTimeFormat('pl-PL', { dateStyle: 'medium', timeStyle: 'short' })

/** Polish plural of "notatka" — 1 notatka, 2–4 notatki (but 12–14 notatek), otherwise notatek. */
function noteNoun(count: number): string {
  if (count === 1) return 'notatka'
  const lastDigit = count % 10
  const lastTwo = count % 100
  return lastDigit >= 2 && lastDigit <= 4 && (lastTwo < 12 || lastTwo > 14) ? 'notatki' : 'notatek'
}

/** Every known opponent as a card linking to their profile, with a name filter; upcoming opponents come first. */
export function OpponentList() {
  const [filter, setFilter] = useState('')
  const [showHidden, setShowHidden] = useState(false)
  const canManage = useIsCoachOrManager()
  const visibleQuery = useOpponents()
  const withHiddenQuery = useOpponentsWithHidden(showHidden)
  const { data: opponents, isLoading, isError } = showHidden ? withHiddenQuery : visibleQuery

  const visible = useMemo(() => {
    const needle = filter.trim().toLowerCase()
    return needle ? opponents?.filter((o) => o.name.toLowerCase().includes(needle)) : opponents
  }, [opponents, filter])

  return (
    <div className="flex w-full flex-col gap-4">
      <Input
        type="search"
        aria-label="Szukaj rywala"
        placeholder="Szukaj rywala…"
        value={filter}
        onChange={(event) => setFilter(event.target.value)}
      />

      {canManage && (
        <Checkbox
          label="Pokaż ukrytych"
          className="self-start"
          checked={showHidden}
          onChange={(event) => setShowHidden(event.target.checked)}
        />
      )}

      {isLoading && <SectionLoading label="Ładowanie rywali…" />}
      {isError && <SectionError message="Nie udało się pobrać rywali." />}
      {opponents?.length === 0 && (
        <EmptyState
          icon="opponents"
          title="Brak rywali."
          description="Pojawią się tu z notatek, wyników i wydarzeń z wpisanym rywalem."
        />
      )}
      {opponents && opponents.length > 0 && visible?.length === 0 && (
        <p className="text-text-muted">Nikt nie pasuje do „{filter}”.</p>
      )}

      <ul className="grid gap-3 sm:grid-cols-2">
        {visible?.map((opponent) => (
          <OpponentCard key={opponent.name} opponent={opponent} canManage={canManage} />
        ))}
      </ul>
    </div>
  )
}

/** One opponent tile: name, record, note count and the next/last game. */
const OpponentCard = memo(function OpponentCard({
  opponent,
  canManage,
}: {
  opponent: OpponentSummary
  canManage: boolean
}) {
  return (
    <li className="relative min-w-0">
      <Link
        to={opponentProfilePath(opponent.name)}
        className={`flex h-full min-w-0 flex-col gap-1 rounded-xl bg-surface-card p-4 transition-colors hover:bg-surface-raised ${
          opponent.isHidden ? 'opacity-60' : ''
        } ${canManage ? 'pr-14' : ''}`}
      >
        <div className="flex flex-col items-start gap-1 sm:flex-row sm:items-center sm:justify-between sm:gap-x-2">
          <p className="line-clamp-2 min-w-0 font-medium break-words">
            {opponent.name}
            {opponent.isHidden && <span className="ml-2 text-xs font-normal text-text-subtle">ukryty</span>}
          </p>
          <RecordBadge wins={opponent.wins} losses={opponent.losses} draws={opponent.draws} />
        </div>
        {opponent.nextEventAtUtc && (
          <p className="text-sm text-warning-400">
            Najbliższy mecz: {dateTimeFormatter.format(new Date(opponent.nextEventAtUtc))}
          </p>
        )}
        {(opponent.noteCount > 0 || opponent.lastPlayedAtUtc) && (
          <p className="text-xs text-text-subtle">
            {[
              opponent.noteCount > 0 && `${opponent.noteCount} ${noteNoun(opponent.noteCount)}`,
              opponent.lastPlayedAtUtc &&
                `ostatnio grane ${dateFormatter.format(new Date(opponent.lastPlayedAtUtc))}`,
            ]
              .filter(Boolean)
              .join(' · ')}
          </p>
        )}
      </Link>
      {canManage && (
        <OpponentActionsMenu
          name={opponent.name}
          isHidden={opponent.isHidden}
          className="absolute right-2 top-2"
        />
      )}
    </li>
  )
})
