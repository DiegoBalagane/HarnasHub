import { memo, useState } from 'react'
import { Button } from '../../../components/ui/Button'
import type { MatchDemoAnalysis } from '../../../services/matchAnalysisApi'
import type { MatchResult } from '../../../services/resultsApi'
import { useResults, useUpdateResult } from '../../results/hooks/useResults'

/** What the demo says that the logged match doesn't, or null when they agree. */
function demoDifference(analysis: MatchDemoAnalysis, result: MatchResult) {
  const scoreDiffers =
    analysis.demoOurScore != null &&
    analysis.demoOpponentScore != null &&
    (analysis.demoOurScore !== result.ourScore || analysis.demoOpponentScore !== result.opponentScore)
  const mapDiffers = !!analysis.demoMapName && analysis.demoMapName !== result.mapName
  if (!scoreDiffers && !mapDiffers) return null

  return {
    ourScore: scoreDiffers ? analysis.demoOurScore! : result.ourScore,
    opponentScore: scoreDiffers ? analysis.demoOpponentScore! : result.opponentScore,
    mapName: mapDiffers ? analysis.demoMapName! : result.mapName,
  }
}

const describe = (ourScore: number, opponentScore: number, mapName: string | null) =>
  `${ourScore}:${opponentScore}, ${mapName ?? 'bez mapy'}`

/** After a demo was attached: shows how it differs from the logged score and map and overwrites them only on request. */
export const AttachDemoOutcome = memo(function AttachDemoOutcome({
  analysis,
}: {
  analysis: MatchDemoAnalysis
}) {
  const results = useResults()
  const updateResult = useUpdateResult()
  const [isDismissed, setIsDismissed] = useState(false)
  const result = results.data?.find((candidate) => candidate.id === analysis.matchResultId)
  const difference = result ? demoDifference(analysis, result) : null

  if (!result || !difference || isDismissed) return null

  function overwrite() {
    const { id, ...current } = result!
    updateResult.mutate({ matchResultId: id, payload: { ...current, ...difference! } })
  }

  return (
    <div className="flex flex-col gap-2 rounded-xl bg-surface-raised p-3 text-sm">
      <p role="alert" className="text-warning-300">
        Demka mówi {describe(difference.ourScore, difference.opponentScore, difference.mapName)}, a w meczu
        jest {describe(result.ourScore, result.opponentScore, result.mapName)}.
      </p>
      <div className="flex flex-wrap gap-2">
        <Button size="sm" isLoading={updateResult.isPending} onClick={overwrite}>
          Nadpisz danymi z demki
        </Button>
        <Button size="sm" variant="secondary" onClick={() => setIsDismissed(true)}>
          Zostaw jak jest
        </Button>
      </div>
      {updateResult.isError && (
        <p role="alert" className="text-danger-400">
          {updateResult.error.message}
        </p>
      )}
    </div>
  )
})
