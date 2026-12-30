import type { BestNade, BestPlayer, BestPlays, BestTactic, BestThrow } from '../../services/bestPlaysApi'
import type { AddNadePayload } from '../../services/nadesApi'
import type { CreateTacticPayload, TacticPlayer, TacticThrow } from '../../services/tacticsApi'
import { formatMovement, formatPitch, setposCommand } from '../nades/lineup'
import type { PointAssignee } from '../tactics/assignee'
import { tacticSummary } from './labels'

/** Where the saved entry belongs. */
type PlaysContext = Pick<BestPlays, 'mapName' | 'side' | 'roundKind'>

/** What the coach may change before a tactic is saved. */
export interface SaveTacticValues extends Pick<CreateTacticPayload, 'name' | 'economy'> {
  players: TacticPlayer[]
  addNades: boolean
}

/** The suggested role of each player, left empty where two players would get the same one. */
export function defaultAssignees(players: readonly BestPlayer[]): Required<PointAssignee>[] {
  return players.map(({ suggestedRole }) => ({
    assignedUserId: null,
    assignedRole:
      players.filter((other) => other.suggestedRole === suggestedRole).length === 1 ? suggestedRole : null,
  }))
}

/** A generated throw without the numbers a saved tactic does not keep. */
const toThrow = ({ share: _share, effect: _effect, ...thrown }: BestThrow): TacticThrow => thrown

export function toTacticPayload(
  { mapName, side, roundKind }: PlaysContext,
  tactic: BestTactic,
  { name, economy, players, addNades }: SaveTacticValues,
): CreateTacticPayload {
  return {
    mapName,
    side,
    name,
    economy,
    note: `Z demek pro. ${tacticSummary(tactic, roundKind)}`,
    players,
    steps: tactic.steps.map((step) => ({ ...step, throws: step.throws.map(toThrow) })),
    addThrowsToNadeLibrary: addNades,
  }
}

/** A library entry has no fields for the stance, so the description carries it. */
export function toNadePayload(
  { mapName, side }: Pick<PlaysContext, 'mapName' | 'side'>,
  nade: BestNade,
): AddNadePayload {
  const { lineup } = nade
  const description = [
    nade.purpose,
    lineup && `Jak rzucić: ${formatMovement(lineup)}, celuj ${formatPitch(lineup.pitch)}.`,
    lineup && setposCommand(lineup),
  ]
    .filter(Boolean)
    .join('\n')

  return {
    mapName,
    side,
    type: nade.type,
    title: nade.title,
    description,
    landingX: nade.landX,
    landingY: nade.landY,
    throwX: nade.throwX,
    throwY: nade.throwY,
  }
}
