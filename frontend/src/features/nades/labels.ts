import type { MapSide } from '../../services/mapStrategyApi'
import type { GrenadeType, MapName } from '../../services/nadesApi'
import { mapSideLabels } from '../map-strategy/labels'

/** Side of a lineup as text, including entries that have none. */
export const nadeSideLabel = (side: MapSide | null) => (side ? mapSideLabels[side] : 'Bez strony')

export const grenadeTypeLabels: Record<GrenadeType, string> = {
  Smoke: 'Dymna',
  Flash: 'Flasha',
  Molotov: 'Molotov',
  Frag: 'Odłamkowy (HE)',
}

/** Short marker shown on a nade's radar pin; the HE grenade goes by the name players use for it. */
export const grenadeTypeMarks: Record<GrenadeType, string> = {
  Smoke: 'D',
  Flash: 'F',
  Molotov: 'M',
  Frag: 'HE',
}

/** Tailwind background class per grenade type, used for both the radar pin and the type-filter chip. */
export const grenadeTypeColors: Record<GrenadeType, string> = {
  Smoke: 'bg-control-border',
  Flash: 'bg-yellow-400',
  Molotov: 'bg-orange-600',
  Frag: 'bg-red-700',
}

/** SVG colour per grenade type (hex, since Tailwind background classes can't colour SVG lines). */
export const grenadeStrokeColors: Record<GrenadeType, string> = {
  Smoke: '#cbd5e1',
  Flash: '#facc15',
  Molotov: '#f97316',
  Frag: '#ef4444',
}

/** Active 2026 map pool, kept in sync with the backend MapName enum. */
export const mapNames: MapName[] = ['Ancient', 'Anubis', 'Cache', 'Dust2', 'Inferno', 'Mirage', 'Nuke']

/** Grenade types in the order filters list them. */
export const grenadeTypes: GrenadeType[] = ['Smoke', 'Flash', 'Molotov', 'Frag']
