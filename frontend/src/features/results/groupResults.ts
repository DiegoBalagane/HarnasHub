import type { MatchCategory, MatchResult } from '../../services/resultsApi'
import { leagueTypeLabels, matchCategories, matchCategoryLabels } from './labels'

/** Results that share a heading: the scrims, one tournament or one league season. */
export interface ResultGroup {
  key: string
  label: string
  results: MatchResult[]
}

/** What the results list is narrowed to; '' means everything. */
export interface ResultFilter {
  map: string
  category: MatchCategory | ''
}

/** Reads a filter from URL parameters, ignoring unknown categories. */
export function filterFromParams(params: URLSearchParams): ResultFilter {
  const category = params.get('category') as MatchCategory | null
  return {
    map: params.get('map') ?? '',
    category: category && matchCategories.includes(category) ? category : '',
  }
}

/** Keeps the results that match the filter. */
export function filterResults(results: readonly MatchResult[], filter: ResultFilter): MatchResult[] {
  return results.filter(
    (result) =>
      (filter.map === '' || result.mapName === filter.map) &&
      (filter.category === '' || result.category === filter.category),
  )
}

function keyOf(result: MatchResult): string {
  if (result.category === 'Tournament') return `tournament:${result.tournamentId}`
  if (result.category === 'League') return `league:${result.leagueId}`
  return 'scrimmage'
}

function labelOf(result: MatchResult): string {
  if (result.category === 'Tournament') return result.tournamentName ?? 'Usunięty turniej'
  if (result.category !== 'League') return matchCategoryLabels.Scrimmage
  if (!result.leagueName) return 'Usunięta liga'
  const type = result.leagueType ? leagueTypeLabels[result.leagueType] : ''
  return `${result.leagueName} — ${result.leagueSeason} (${type})`
}

/** Splits newest-first results into scrims, tournaments and league seasons, the freshest group first. */
export function groupResults(results: readonly MatchResult[]): ResultGroup[] {
  const groups = new Map<string, ResultGroup>()
  for (const result of results) {
    const key = keyOf(result)
    const existing = groups.get(key)
    if (existing) existing.results.push(result)
    else groups.set(key, { key, label: labelOf(result), results: [result] })
  }

  return [...groups.values()].sort(
    (a, b) => new Date(b.results[0].playedAtUtc).getTime() - new Date(a.results[0].playedAtUtc).getTime(),
  )
}
