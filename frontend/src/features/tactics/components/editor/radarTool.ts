import type { GrenadeType } from '../../../../services/nadesApi'
import type { RadarPoint } from '../../../nades/throwPoints'

/** What the next click on the editor's radar does; without a tool it does nothing. */
export type RadarTool =
  | { kind: 'place'; slot: number }
  /** A new throw: the start first, unless already known, then the landing spot. */
  | { kind: 'throw'; slot: number | null; type: GrenadeType; from: RadarPoint | null }
  | { kind: 'throwFrom'; key: string }
  | { kind: 'point' }
  | { kind: 'bomb' }

export function toolInstruction(tool: RadarTool): string {
  switch (tool.kind) {
    case 'place':
      return `Kliknij na mapie, gdzie stoi gracz ${tool.slot}.`
    case 'throw':
      return tool.from ? 'Kliknij na mapie, gdzie granat ma spaść.' : 'Kliknij na mapie, skąd leci granat.'
    case 'throwFrom':
      return 'Kliknij na mapie, skąd leci granat.'
    case 'point':
      return 'Kliknij na mapie, gdzie dodać notatkę.'
    case 'bomb':
      return 'Kliknij na mapie, gdzie leży bomba.'
  }
}
