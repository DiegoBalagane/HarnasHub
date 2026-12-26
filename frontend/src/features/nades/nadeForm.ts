import type { MapSide } from '../../services/mapStrategyApi'
import type { GrenadeType } from '../../services/nadesApi'

/** Text of the nade form; an empty side means none chosen yet. */
export interface NadeFormValues {
  type: GrenadeType
  side: MapSide | ''
  title: string
  description: string
  youtubeUrl: string
}
