import { scoreToneClass } from '../scoreTone'
import { useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import type { MatchResult } from '../../../services/resultsApi'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { opponentProfilePath } from '../../opponents/paths'
import { useDeleteResult, useResults } from '../hooks/useResults'
import { leagueTypeLabels, matchCategoryLabels } from '../labels'
import { EditResultForm } from './EditResultForm'
import { SectionLoading, SectionError } from '../../../components/ui/SectionStates'
import { Icon } from '../../../components/ui/Icon'
import { confirmAction } from '../../../components/confirmAction'

const dateFormatter = new Intl.DateTimeFormat('pl-PL', { dateStyle: 'medium' })

interface Group {
  key: string
  label: string
  results: MatchResult[]
}

/** Splits results into Scrimmage (flat) / Tournament (per tournament) / League (per season+type) groups, most recent group first. */
function groupResults(results: MatchResult[]): Group[] {
  const groups = new Map<string, Group>()

  for (const result of results) {
    const key =
      result.category === 'Tournament'
        ? `tournament:${result.tournamentId}`
        : result.category === 'League'
          ? `league:${result.leagueId}`
          : 'scrimmage'

    const label =
      result.category === 'Tournament'
        ? (result.tournamentName ?? 'Usunięty turniej')
        : result.category === 'League'
          ? result.leagueName
            ? `${result.leagueName} — ${result.leagueSeason} (${result.leagueType ? leagueTypeLabels[result.leagueType] : ''})`
            : 'Usunięta liga'
          : matchCategoryLabels.Scrimmage

    const existing = groups.get(key)
    if (existing) {
      existing.results.push(result)
    } else {
      groups.set(key, { key, label, results: [result] })
    }
  }

  // Each bucket is already sorted by playedAtUtc (results arrive newest-first); order the buckets
  // themselves by their most recent result so the freshest tournament/league surfaces first.
  return [...groups.values()].sort(
    (a, b) => new Date(b.results[0].playedAtUtc).getTime() - new Date(a.results[0].playedAtUtc).getTime(),
  )
}

/** Lists logged results grouped by tournament/league (scrims stay flat); each row links to the match detail page. */
export function ResultList() {
  const { data: results, isLoading, isError } = useResults()
  const groups = useMemo(() => groupResults(results ?? []), [results])

  if (isLoading) {
    return <SectionLoading label="Ładowanie wyników…" />
  }

  if (isError) {
    return <SectionError message="Nie udało się pobrać wyników." />
  }

  if (results?.length === 0) {
    return (
      <p className="text-text-muted">
        Brak zapisanych wyników. Dodaj pierwszy przyciskiem „+ Dodaj wynik” — statystyki graczy pojawią się po
        zaimportowaniu demki.
      </p>
    )
  }

  return (
    <div className="flex w-full flex-col gap-5">
      {groups.map((group) => (
        <section key={group.key} className="flex flex-col gap-2">
          <h3 className="text-sm font-semibold text-text-muted">{group.label}</h3>
          <ul className="flex flex-col gap-3">
            {group.results.map((result) => (
              <ResultCard key={result.id} result={result} />
            ))}
          </ul>
        </section>
      ))}
    </div>
  )
}

interface ResultCardProps {
  result: MatchResult
}

function ResultCard({ result }: ResultCardProps) {
  const canManage = useIsCoachOrManager()
  const deleteResult = useDeleteResult()
  const [isEditing, setIsEditing] = useState(false)

  async function handleDelete(event: React.MouseEvent) {
    event.stopPropagation()
    if (
      await confirmAction({
        title: 'Usunąć wynik?',
        message: `Wynik meczu vs ${result.opponent} zniknie. Tej operacji nie można cofnąć.`,
      })
    ) {
      deleteResult.mutate(result.id)
    }
  }

  function handleEdit(event: React.MouseEvent) {
    event.stopPropagation()
    setIsEditing((current) => !current)
  }

  return (
    <li className="rounded-md border border-surface-border p-4">
      <div className="flex w-full flex-wrap items-center justify-end gap-2">
        <Link
          to={`/results/${result.id}`}
          className="flex min-h-11 min-w-0 flex-1 basis-56 flex-wrap items-center justify-between gap-x-3 text-left hover:text-white"
        >
          <p className="font-medium">
            vs {result.opponent}{' '}
            <span className={`score ${scoreToneClass(result.ourScore, result.opponentScore)}`}>
              {result.ourScore}:{result.opponentScore}
            </span>
          </p>
          <span className="text-sm whitespace-nowrap text-text-subtle">
            {dateFormatter.format(new Date(result.playedAtUtc))}
          </span>
        </Link>
        <Link
          to={opponentProfilePath(result.opponent)}
          title="Profil przeciwnika"
          aria-label="Profil przeciwnika"
          className="inline-flex min-h-11 min-w-11 shrink-0 items-center justify-center lg:min-h-0 lg:min-w-0 rounded-md px-2 py-1 text-sm text-text-subtle transition hover:bg-surface-raised hover:text-primary-400"
        >
          <Icon name="opponents" className="h-4 w-4" />
        </Link>
        {canManage && (
          <>
            <button
              type="button"
              title="Edytuj wynik"
              onClick={handleEdit}
              className="shrink-0 rounded-md px-2 py-1 text-sm text-text-subtle transition hover:bg-surface-raised hover:text-text"
            >
              <Icon name="edit" className="h-4 w-4" />
            </button>
            <button
              type="button"
              title="Usuń wynik"
              onClick={handleDelete}
              disabled={deleteResult.isPending}
              className="shrink-0 rounded-md px-2 py-1 text-sm text-text-subtle transition hover:bg-danger-950/40 hover:text-danger-400 disabled:opacity-50"
            >
              <Icon name="close" className="h-4 w-4" />
            </button>
          </>
        )}
      </div>
      {result.mapName && <p className="text-sm text-text-muted">Mapa: {result.mapName}</p>}
      {result.notes && <p className="mt-1 text-sm text-text-muted">{result.notes}</p>}

      {isEditing && <EditResultForm result={result} onClose={() => setIsEditing(false)} />}
    </li>
  )
}
