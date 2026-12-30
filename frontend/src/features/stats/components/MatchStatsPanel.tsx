import { useState } from 'react'
import { Button } from '../../../components/ui/Button'
import { SectionError, SectionLoading } from '../../../components/ui/SectionStates'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { UnrecognizedPlayers } from '../../match-analysis/components/UnrecognizedPlayers'
import { useRoster } from '../../roster/hooks/useRoster'
import { playsMatches } from '../../roster/labels'
import { useMatchStats } from '../hooks/useStats'
import { DeathMapView } from './DeathMapView'
import { ManualStatForm } from './ManualStatForm'
import { MatchStatsTable } from './MatchStatsTable'

interface MatchStatsPanelProps {
  matchResultId: string
  /** Needed to draw the death-map radar image — omitted (or a map outside the current pool) just hides that section. */
  mapName?: string | null
  selectedPlayer?: string
  onSelectPlayer?: (statId: string) => void
}

/** Per-player stats of a match with the death map; typing a line by hand is tucked away for Coach/Manager. */
export function MatchStatsPanel({
  matchResultId,
  mapName,
  selectedPlayer,
  onSelectPlayer,
}: MatchStatsPanelProps) {
  const stats = useMatchStats(matchResultId, true)
  const { data: roster } = useRoster()
  const canAddStats = useIsCoachOrManager()
  const [isManualOpen, setIsManualOpen] = useState(false)

  const lines = stats.data ?? []
  const tracked = new Set(lines.map((stat) => stat.userId))
  const available = (roster ?? [])
    .filter((member) => playsMatches(member) && !tracked.has(member.id))
    .map((member) => ({ id: member.id, displayName: member.inGameNickname ?? member.displayName }))
  const unconnected = lines.flatMap((stat) =>
    stat.userId === null && stat.steamId64 ? [{ steamId64: stat.steamId64, name: stat.displayName }] : [],
  )

  return (
    <div className="flex min-w-0 flex-col gap-3">
      {stats.isLoading ? (
        <SectionLoading label="Ładowanie statystyk…" />
      ) : stats.isLoadingError ? (
        <SectionError message="Nie udało się pobrać statystyk." compact />
      ) : lines.length === 0 ? (
        <p className="text-sm text-text-muted">
          {canAddStats
            ? 'Brak statystyk. Pojawią się po dołączeniu demki na zakładce „Rundy”.'
            : 'Brak statystyk. Pojawią się, gdy trener lub manager dołączy demkę.'}
        </p>
      ) : (
        <MatchStatsTable matchResultId={matchResultId} stats={lines} selectedPlayer={selectedPlayer} />
      )}

      {unconnected.length > 0 && <UnrecognizedPlayers players={unconnected} savedNote="Gracz przypisany." />}

      {mapName && lines.length > 0 && (
        <DeathMapView
          mapName={mapName}
          selectedPlayer={selectedPlayer}
          onSelectPlayer={onSelectPlayer}
          players={lines.map((stat) => ({
            key: stat.id,
            name: stat.displayName,
            deathPositions: stat.deathPositions,
          }))}
        />
      )}

      {canAddStats && available.length > 0 && (
        <div className="flex flex-col gap-3">
          <Button
            variant="ghost"
            className="self-start"
            aria-expanded={isManualOpen}
            onClick={() => setIsManualOpen(!isManualOpen)}
          >
            {isManualOpen ? 'Ukryj wpisywanie ręczne' : 'Dodaj statystyki ręcznie'}
          </Button>
          {isManualOpen && <ManualStatForm matchResultId={matchResultId} players={available} />}
        </div>
      )}
    </div>
  )
}
