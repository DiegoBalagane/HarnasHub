import { useMemo, useState } from 'react'
import type { BestPlays } from '../../../services/bestPlaysApi'
import type { DemoNade } from '../../../services/tacticsApi'
import { RadarSection } from './RadarSection'
import { TacticCard } from './TacticCard'

/** Recommended tactics in the server's order; the radar shows one of them (the first by default). */
export function TacticResults({ plays, jobId }: { plays: BestPlays; jobId: string }) {
  const [chosenId, setChosenId] = useState<number | null>(null)
  const shown = plays.tactics.find((tactic) => tactic.id === chosenId) ?? plays.tactics[0]
  const grenades = useMemo<DemoNade[]>(
    () =>
      (shown?.nades ?? []).map((nade, index) => ({
        id: index,
        type: nade.type,
        throwerName: nade.title,
        throwerSteamId: null,
        side: plays.side,
        throwX: nade.throwX,
        throwY: nade.throwY,
        landX: nade.landX,
        landY: nade.landY,
        secondsIntoRound: nade.second,
      })),
    [shown, plays.side],
  )
  const highlighted = useMemo(() => new Set(grenades.map((grenade) => grenade.id)), [grenades])

  return (
    <RadarSection
      title="Taktyki"
      mapName={plays.mapName}
      grenades={grenades}
      highlighted={highlighted}
      positions={shown?.positions}
      legend={`Na radarze: ${shown?.name ?? ''}. Kropka = skąd rzut, znacznik = dokąd, kwadrat z numerem = pozycja.`}
      shortage={plays.tacticsShortage}
    >
      {(reveal) =>
        plays.tactics.map((tactic) => (
          <TacticCard
            key={`${jobId}:${tactic.id}`}
            tactic={tactic}
            plays={plays}
            savedKey={`${jobId}:tactic:${tactic.id}`}
            isShown={shown?.id === tactic.id}
            onShow={(id) => {
              setChosenId(id)
              reveal()
            }}
          />
        ))
      }
    </RadarSection>
  )
}
