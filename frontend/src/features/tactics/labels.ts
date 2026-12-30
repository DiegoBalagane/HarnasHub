import type { EconomyType, TacticPhase } from '../../services/tacticsApi'
import type { TacticEffectiveness } from '../../services/tacticMatchingApi'
import { plural } from '../opponentReport/demoLabels'

export const economyLabels: Record<EconomyType, string> = {
  Eco: 'Eco',
  ForceBuy: 'Force buy',
  FullBuy: 'Full buy',
  AntiEco: 'Anti-eco',
  Pistol: 'Pistolówka',
}

/** All economy types, in the order they appear in filters/selects. */
export const economyTypes: EconomyType[] = ['Pistol', 'Eco', 'ForceBuy', 'FullBuy', 'AntiEco']

export const tacticPhaseLabels: Record<TacticPhase, string> = {
  Setup: 'Ustawienie',
  MidControl: 'Zajęcie mida',
  MapControl: 'Kontrola mapy',
  ExecuteA: 'Wejście na A',
  ExecuteB: 'Wejście na B',
  Plant: 'Podłożenie bomby',
  PostPlant: 'Po podłożeniu',
  Rotation: 'Rotacja',
  Hold: 'Obrona',
  Retake: 'Odbijanie',
  Other: 'Inny moment',
}

/** "Skuteczność: 5/8 rund (63%)" — rounds won out of rounds automatically matched to a tactic. */
export function formatEffectiveness(effectiveness: TacticEffectiveness | undefined): string {
  if (!effectiveness || effectiveness.roundsPlayed === 0) return 'Skuteczność: brak dopasowanych rund'
  const percent = Math.round((100 * effectiveness.roundsWon) / effectiveness.roundsPlayed)
  return `Skuteczność: ${effectiveness.roundsWon}/${effectiveness.roundsPlayed} ${plural(effectiveness.roundsPlayed, 'runda', 'rundy', 'rund')} (${percent}%)`
}

/** Shown wherever effectiveness is requested for a map whose radar fit isn't verified. */
export const UNCALIBRATED_MAP_MESSAGE =
  'Mapa niekalibrowana — pozycje niedostępne, skuteczność taktyk nie jest liczona.'
