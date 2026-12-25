import type {
  DemoSourceStatus,
  FindingCategory,
  OpponentAiStatus,
  OpponentFinding,
} from '../../services/opponentDemoInsightsApi'
import { confidenceLabels } from './labels'
import { buyLabels, grenadeLabels, timingLabels } from './tendencyLabels'

export const findingCategoryLabels: Record<FindingCategory, string> = {
  T: 'T',
  CT: 'CT',
  Economy: 'Ekonomia',
  Grenades: 'Granaty',
  Players: 'Gracze',
}

export const sourceStatusLabels: Record<DemoSourceStatus, string> = {
  Included: 'Rozpoznano rywala',
  Duplicate: 'Duplikat — nie liczy się drugi raz',
  TeamUnknown: 'Nie rozpoznano drużyny rywala',
  Unreadable: 'Nie udało się odczytać',
  MapOutsidePool: 'Mapa spoza puli — nie liczy się',
}

/** Why there is no AI summary to show (coach/manager). */
export const opponentAiStatusMessages: Record<
  Exclude<OpponentAiStatus, 'Ready' | 'NotConfigured'>,
  string
> = {
  NotGenerated: 'Nie ma jeszcze podsumowania AI dla aktualnych danych.',
  CostLimitExceeded: 'Zapytanie przekroczyłoby limit kosztu, więc nie zostało wysłane.',
  Failed: 'Nie udało się wygenerować podsumowania AI. Spróbuj ponownie później.',
  NotEnoughData: 'Za mało rund z demek na podsumowanie AI.',
}

/** Polish plural: 1 demka, 2 demki, 5 demek. */
export function plural(count: number, one: string, few: string, many: string): string {
  if (count === 1) return one
  const lastTwo = count % 100
  const last = count % 10
  return last >= 2 && last <= 4 && (lastTwo < 12 || lastTwo > 14) ? few : many
}

/** "18 z 24 rund T · 2 demki · pewność średnia". */
export function findingEvidence(finding: OpponentFinding): string {
  return [
    `${finding.count} z ${finding.sample} ${finding.unit}`,
    `${finding.demos} ${plural(finding.demos, 'demka', 'demki', 'demek')}`,
    `pewność ${confidenceLabels[finding.confidence]}`,
  ].join(' · ')
}

const metricNames: Record<string, string> = {
  Target: 'cel',
  Timing: 'tempo',
  Grenade: 'granat',
  PistolTarget: 'cel na pistolówce',
  Setup: 'ustawienie',
  Stack: 'stack',
  AwpArea: 'fragi AWP',
  EarlyKill: 'wczesny frag',
  Retake: 'retake',
  Save: 'save',
  RetakeWon: 'wygrany retake',
  Buy: 'wygrane z zakupem',
  AfterLostPistol: 'zakup po przegranym pistolu',
}

/** A readable name of an AI metric id such as "Mirage:T:Grenade:Smoke:A". */
export function metricLabel(id: string): string {
  const [first, ...rest] = id.split(':')
  const economy = first === 'Economy'
  const [side, name, ...variants] = economy ? ['', ...rest] : rest
  const readable = variants.map(
    (variant) =>
      (name === 'Timing' && timingLabels[variant]) ||
      ((name === 'Buy' || name === 'AfterLostPistol') && buyLabels[variant]) ||
      grenadeLabels[variant as keyof typeof grenadeLabels] ||
      variant,
  )
  const head = economy ? 'Ekonomia' : `${first} ${side}`
  return `${head}: ${[metricNames[name] ?? name, ...readable].join(' ')}`
}
