import type { MapSide } from '../../services/mapStrategyApi'
import type { GrenadeType } from '../../services/nadesApi'
import type { ThrowPoints } from './throwPoints'

/** State of the nade form; an empty side means none chosen yet, an empty title asks for the automatic name. */
export interface NadeFormValues {
  type: GrenadeType
  side: MapSide | ''
  title: string
  description: string
  youtubeUrl: string
  points: ThrowPoints
}
