import type { VetoAction, VetoStepInput } from '../../services/vetoApi'
import { mapNames } from '../nades/labels'

const templateActions = {
  BO1: ['Ban', 'Ban', 'Ban', 'Ban', 'Ban', 'Ban', 'Decider'],
  BO3: ['Ban', 'Ban', 'Pick', 'Pick', 'Ban', 'Ban', 'Decider'],
} satisfies Record<string, VetoAction[]>

export type VetoFormat = keyof typeof templateActions

export const vetoFormats = Object.keys(templateActions) as VetoFormat[]

/** A ready veto sequence: teams alternate starting with us, each step holds a different map to be swapped. */
export function vetoTemplate(format: VetoFormat): VetoStepInput[] {
  return templateActions[format].slice(0, mapNames.length).map((action, index) => ({
    actor: index % 2 === 0 ? 'Us' : 'Opponent',
    action,
    mapName: mapNames[index],
  }))
}
