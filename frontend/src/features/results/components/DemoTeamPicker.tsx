import { memo } from 'react'
import type { AnalyzeDemoResult } from '../../../services/resultsApi'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { useRoster } from '../../roster/hooks/useRoster'

/** Props of {@link DemoTeamPicker}. */
interface DemoTeamPickerProps {
  analysis: AnalyzeDemoResult
  selectedTeam: 'A' | 'B' | ''
  onPickTeam: (team: 'A' | 'B') => void
}

/** "Which team is us" radio cards, marking the one the signed-in user played in (by their linked SteamID). */
export const DemoTeamPicker = memo(function DemoTeamPicker({
  analysis,
  selectedTeam,
  onPickTeam,
}: DemoTeamPickerProps) {
  const userId = useAuthStore((state) => state.userId)
  const { data: roster } = useRoster()
  const mySteamId = roster?.find((member) => member.id === userId)?.steamId64

  return (
    <div className="flex flex-col gap-2 sm:flex-row">
      {(['A', 'B'] as const).map((team) => {
        const preview = team === 'A' ? analysis.teamA : analysis.teamB
        return (
          <label
            key={team}
            className={`min-h-11 min-w-0 flex-1 cursor-pointer rounded-lg border px-3 py-2 transition-colors focus-within:outline-2 focus-within:outline-primary-500 ${
              selectedTeam === team
                ? 'border-primary-500 bg-primary-950/30'
                : 'border-control-border bg-surface-card'
            }`}
          >
            <input
              type="radio"
              name="demoTeam"
              className="sr-only"
              checked={selectedTeam === team}
              onChange={() => onPickTeam(team)}
            />
            <span className="block break-words text-text">
              {preview.playerNames.join(', ')} — {preview.ourScore}:{preview.opponentScore}
            </span>
            {mySteamId && preview.steamIds.includes(mySteamId) && (
              <span className="block text-xs text-primary-400">Tu grasz Ty</span>
            )}
          </label>
        )
      })}
    </div>
  )
})
