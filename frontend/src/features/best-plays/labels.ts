import type { BestNade, BestTactic, Estimate, EvidenceLevel, RoundKind } from '../../services/bestPlaysApi'
import { plural } from '../opponentReport/demoLabels'

/** What stands around the radar of a result on desktop: page header, generate bar, pager, result heading and the
 * playback controls. */
export const RESULT_HEADER_HEIGHT = '27rem'

/** Fixed sentence shown under every result. */
export const DISCLAIMER = 'To zależności z rozegranych rund, nie dowód, że granat lub taktyka wygrywa rundę.'

export const evidenceLabels: Record<EvidenceLevel, string> = {
  Confirmed: 'Sprawdzone',
  Preliminary: 'Mało rund',
  Example: 'Przykład z jednego meczu',
  Frequent: 'Często grane',
}

export const roundKindLabels: Record<RoundKind, string> = {
  Any: 'Dowolna',
  Pistol: 'Pistolówka',
  Eco: 'Eco',
  Force: 'Force',
  Full: 'Full buy',
}

export const roundKinds: RoundKind[] = ['Any', 'Pistol', 'Eco', 'Force', 'Full']

/** Pistol, eco and force plays are chosen by how often they happen, not by what they win. */
export const isByFrequency = (kind: RoundKind) => kind === 'Pistol' || kind === 'Eco' || kind === 'Force'

const kindNames: Record<Exclude<RoundKind, 'Any' | 'Pistol'>, string> = {
  Eco: 'eco',
  Force: 'force',
  Full: 'full buy',
}

/** The kind after "z 9 …": "41 pistolówek", "1 rundy eco". `anyRounds` names the rounds of no particular kind. */
export function countedRounds(kind: RoundKind, count: number, anyRounds = ''): string {
  if (kind === 'Pistol') return `${count} ${count === 1 ? 'pistolówki' : 'pistolówek'}`
  const rounds = `${count} ${count === 1 ? 'rundy' : 'rund'}`
  const name = kind === 'Any' ? anyRounds : kindNames[kind]
  return name ? `${rounds} ${name}` : rounds
}

const decimal = new Intl.NumberFormat('pl-PL', { maximumFractionDigits: 1 })

/** Fraction of one as a whole percentage, e.g. "54%". */
export const formatPercent = (fraction: number) => `${Math.round(fraction * 100)}%`

export const proMatches = (series: number) =>
  `${series} ${plural(series, 'spotkaniu', 'spotkaniach', 'spotkaniach')} pro`

/** "Zagrane w 9 z 41 pistolówek, wygrane 4."; an example has no count to give, only how its round ended. */
export function tacticSummary(
  { evidence, rounds, wins, totalRounds, modelWon }: BestTactic,
  kind: RoundKind,
): string {
  if (evidence === 'Example') {
    return (
      `Przykład z jednego meczu (runda ${modelWon ? 'wygrana' : 'przegrana'}). Za mało podobnych wśród ` +
      `${countedRounds(kind, totalRounds, 'z zakupem')}, żeby policzyć, jak często tak się gra.`
    )
  }
  const sample = `Zagrane w ${rounds} z ${countedRounds(kind, totalRounds, 'z zakupem')}`
  return wins === null ? `${sample}.` : `${sample}, wygrane ${wins}.`
}

/** "Rzucony tak w 9 z 41 pistolówek, wygrane 4." */
export const nadeSummary = ({ rounds, wins, totalRounds }: BestNade, kind: RoundKind) =>
  `Rzucony tak w ${rounds} z ${countedRounds(kind, totalRounds)}, wygrane ${wins}.`

export const expectedSentence = (expected: number, actual: number) =>
  `Zwykle przy takim ekwipunku wygrywa się ${formatPercent(expected)} rund, tu ${formatPercent(actual)}.`

/** The uncertainty of a tactic's win share: the 95% interval of its difference, put around the usual share. */
export function rangeSentence(expected: number, { low, high }: Estimate): string {
  if (low === null || high === null) return 'Za mało spotkań, żeby ocenić, na ile pewna jest ta liczba.'
  const clamp = (value: number) => Math.min(1, Math.max(0, value))
  return (
    `Przy tylu meczach prawdziwy wynik może być gdzieś od ${formatPercent(clamp(expected + low))} ` +
    `do ${formatPercent(clamp(expected + high))}.`
  )
}

const more = (count: number) => (count > 0 ? 'więcej' : 'mniej')

/** How a grenade's rounds went next to those of an average throw, counted in rounds out of 100. */
export function comparedToAverage({ value, low, high }: Estimate): string {
  const wins = Math.round(value * 100)
  const count = Math.abs(wins)
  const main =
    wins === 0
      ? 'Wygranych rund tyle samo co po przeciętnym rzucie.'
      : `Na 100 rund ok. ${count} ${plural(count, 'wygrana', 'wygrane', 'wygranych')} ${more(wins)} niż po przeciętnym rzucie.`
  if (low === null || high === null) return main
  const bound = (fraction: number) => {
    const rounds = Math.round(fraction * 100)
    return rounds === 0 ? '0' : `${Math.abs(rounds)} ${more(rounds)}`
  }
  return `${main} Przy tylu meczach: od ${bound(low)} do ${bound(high)}.`
}

/** Per-throw number, "brak danych" when it was not collected. */
export const formatPerThrow = (value: number | null) =>
  value === null ? 'brak danych' : decimal.format(value)

/** The grenade view has the play button and the legend under the radar, so it leaves more room. */
export const NADE_HEADER_HEIGHT = '30rem'
