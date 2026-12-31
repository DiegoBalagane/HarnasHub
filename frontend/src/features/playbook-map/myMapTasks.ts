import type { MapSide } from '../../services/mapStrategyApi'
import type { EconomyType, MyTacticTask } from '../../services/tacticsApi'
import { economyTypes } from '../tactics/labels'

/** What one tactic asks of me, in a single line. */
export interface MapTacticRow {
  tacticId: string
  tacticName: string
  /** The slot or slots I play; null when the tactic only has notes or throws for me. */
  playerLabel: string | null
  description: string | null
}

export interface EconomyGroup {
  economy: EconomyType
  rows: MapTacticRow[]
}

/** My tactics of one side by round economy: pistol, eco, force, full, anti-eco; empty groups are left out. */
export function groupByEconomy(tasks: MyTacticTask[], side: MapSide): EconomyGroup[] {
  const tactics = new Map<string, MyTacticTask[]>()
  for (const task of tasks) {
    if (task.side === side) tactics.set(task.tacticId, [...(tactics.get(task.tacticId) ?? []), task])
  }

  return economyTypes.flatMap((economy) => {
    const rows = [...tactics.values()].filter((own) => own[0].economy === economy).map((own) => toRow(own))
    return rows.length > 0 ? [{ economy, rows }] : []
  })
}

function toRow(tasks: MyTacticTask[]): MapTacticRow {
  const slots = tasks.filter((task) => task.kind === 'Player')
  const described = slots.length > 0 ? slots : tasks
  return {
    tacticId: tasks[0].tacticId,
    tacticName: tasks[0].tacticName,
    playerLabel: slots.map((task) => task.playerLabel).join(', ') || null,
    description: described.find((task) => task.description)?.description ?? null,
  }
}

export interface MapNade {
  id: string
  title: string
}

/** The library grenades behind my throws and points of one side, each once. */
export function myNades(tasks: MyTacticTask[], side: MapSide): MapNade[] {
  const nades = new Map<string, string>()
  for (const task of tasks) {
    // A title is missing when the library entry was deleted since.
    if (task.side === side && task.nadeEntryId && task.nadeTitle) nades.set(task.nadeEntryId, task.nadeTitle)
  }
  return [...nades].map(([id, title]) => ({ id, title }))
}
