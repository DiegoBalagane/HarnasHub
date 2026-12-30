import { memo } from 'react'
import { Link } from 'react-router-dom'
import { confirmAction } from '../../../components/confirmAction'
import { Card } from '../../../components/ui/Card'
import { Select } from '../../../components/ui/Input'
import { toast } from '../../../components/ui/toastStore'
import { ApiError } from '../../../services/apiClient'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { useRoster, useUpdateSteamId64 } from '../../roster/hooks/useRoster'
import type { DemoPlayer } from '../demoPlayers'

interface UnrecognizedPlayersProps {
  /** Demo participants to match against the roster; those already linked are hidden. */
  players: readonly DemoPlayer[]
  /** Said after a player is assigned, e.g. that the demo has to be attached again. */
  savedNote: string
}

/** Demo players no account is linked to: a Manager says who each one is, a player is offered "Połącz ze Steam". */
export const UnrecognizedPlayers = memo(function UnrecognizedPlayers({
  players,
  savedNote,
}: UnrecognizedPlayersProps) {
  const isManager = useAuthStore((state) => state.role === 'Manager')
  const userId = useAuthStore((state) => state.userId)
  const { data: roster } = useRoster()
  const assign = useUpdateSteamId64()

  if (!roster) return null

  const linked = new Set(roster.map((member) => member.steamId64))
  const unknown = players.filter((player) => !linked.has(player.steamId64))
  // Whoever is in the demo did play, a coach included; only an account without a role is left out.
  const free = roster.filter((member) => !member.steamId64 && member.role !== 'Guest')
  const me = roster.find((member) => member.id === userId)

  if (unknown.length === 0 || free.length === 0) return null

  async function handleAssign(player: DemoPlayer, memberId: string) {
    const member = free.find((candidate) => candidate.id === memberId)
    if (!member) return
    const confirmed = await confirmAction({
      title: 'Przypisać konto Steam?',
      message: `Konto gracza „${player.name}” z demki zostanie połączone z: ${member.inGameNickname ?? member.displayName}.`,
      confirmLabel: 'Przypisz',
    })
    if (!confirmed) return
    assign.mutate(
      { userId: memberId, steamId64: player.steamId64 },
      {
        onSuccess: () => toast(savedNote, { tone: 'success' }),
        onError: (error) =>
          toast(error instanceof ApiError ? error.message : 'Nie udało się przypisać gracza.', {
            tone: 'error',
          }),
      },
    )
  }

  return (
    <Card className="flex flex-col gap-3 text-sm">
      <h2 className="text-base font-semibold">Nierozpoznani gracze z demki</h2>
      {!isManager ? (
        <p className="text-text-muted">
          {me && !me.steamId64 ? (
            <>
              Nie wiemy, który gracz to Ty.{' '}
              <Link to="/settings" className="text-primary-400 underline">
                Połącz ze Steam
              </Link>
              , a kolejne demki rozpoznają Cię same.
            </>
          ) : (
            'Manager może przypisać tych graczy do kont w składzie.'
          )}
        </p>
      ) : (
        <ul className="flex flex-col gap-2">
          {unknown.map((player) => (
            <li key={player.steamId64} className="grid items-center gap-1 sm:grid-cols-2 sm:gap-3">
              <span className="min-w-0 truncate" title={player.name}>
                {player.name}
              </span>
              <Select
                aria-label={`${player.name} to…`}
                value=""
                disabled={assign.isPending}
                onChange={(event) => void handleAssign(player, event.target.value)}
              >
                <option value="">To jest…</option>
                {free.map((member) => (
                  <option key={member.id} value={member.id}>
                    {member.inGameNickname ?? member.displayName}
                  </option>
                ))}
              </Select>
            </li>
          ))}
        </ul>
      )}
    </Card>
  )
})
