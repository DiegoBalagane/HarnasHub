import { useCallback, useMemo, useState } from 'react'
import type { BestPlays } from '../../../services/bestPlaysApi'
import type { DemoNade } from '../../../services/tacticsApi'
import { useNades } from '../../nades/hooks/useNades'
import { NadeCard } from './NadeCard'
import { RadarSection } from './RadarSection'

/** Recommended grenades in the server's order, all on one radar; one can be singled out. */
export function NadeResults({ plays, jobId }: { plays: BestPlays; jobId: string }) {
  const [shownId, setShownId] = useState<number | null>(null)
  const { data: library } = useNades({ mapName: plays.mapName })
  const grenades = useMemo<DemoNade[]>(
    () =>
      plays.nades.map((nade) => ({
        id: nade.id,
        type: nade.type,
        throwerName: nade.title,
        throwerSteamId: null,
        side: plays.side,
        throwX: nade.throwX,
        throwY: nade.throwY,
        landX: nade.landX,
        landY: nade.landY,
        secondsIntoRound: nade.medianSecond,
      })),
    [plays],
  )
  const highlighted = useMemo(
    () => new Set(shownId === null ? grenades.map((grenade) => grenade.id) : [shownId]),
    [grenades, shownId],
  )
  const toggle = useCallback((id: number) => setShownId((current) => (current === id ? null : id)), [])

  return (
    <RadarSection
      title="Granaty"
      mapName={plays.mapName}
      grenades={grenades}
      highlighted={highlighted}
      legend="Kropka = skąd rzut, znacznik z literą = dokąd (D dymna, F flasha, M molotov, G odłamkowy)."
      shortage={plays.nadesShortage}
    >
      {(reveal) =>
        plays.nades.map((nade) => (
          <NadeCard
            key={`${jobId}:${nade.id}`}
            nade={nade}
            plays={plays}
            savedKey={`${jobId}:nade:${nade.id}`}
            library={library}
            isShown={shownId === nade.id}
            onShow={(id) => {
              toggle(id)
              reveal()
            }}
          />
        ))
      }
    </RadarSection>
  )
}
