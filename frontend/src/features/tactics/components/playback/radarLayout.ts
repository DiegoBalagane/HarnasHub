import type { CSSProperties } from 'react'
import type { MapName } from '../../../../services/nadesApi'
import { mapAspectRatios } from '../../../nades/labels'

/** The two columns of a tactic screen: on desktop the radar is as tall as the window allows (`taken` is the height used
 * by everything else) and the text scrolls beside it; on a phone they stand one under the other. */
export function radarLayout(mapName: MapName, taken: string) {
  return {
    className:
      'flex w-full flex-col gap-4 lg:grid lg:grid-cols-[minmax(0,var(--radar-w))_minmax(20rem,1fr)] lg:items-start',
    style: {
      '--radar-h': `max(18rem, calc(100dvh - ${taken}))`,
      '--radar-w': `min(48rem, calc(var(--radar-h) * ${mapAspectRatios[mapName].toFixed(3)}))`,
    } as CSSProperties,
  }
}
