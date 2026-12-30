import { SectionError, SectionLoading } from '../../../components/ui/SectionStates'
import { useTeamGoals } from '../hooks/useGoals'
import { GoalList } from './GoalList'

/** Every player's goals under their name; players without one are left out. */
export function TeamGoals({ players }: { players: { id: string; name: string }[] }) {
  const results = useTeamGoals(players.map((player) => player.id))

  if (results.some((result) => result.isPending)) return <SectionLoading label="Ładowanie celów…" compact />

  const withGoals = players
    .map((player, index) => ({ ...player, goals: results[index].data ?? [] }))
    .filter((player) => player.goals.length > 0)

  return (
    <>
      {results.some((result) => result.isError) && (
        <SectionError message="Nie udało się pobrać części celów." compact />
      )}
      {withGoals.map((player) => (
        <section key={player.id} className="flex flex-col gap-2">
          <h3 className="text-sm font-semibold text-text-muted">{player.name}</h3>
          <GoalList goals={player.goals} />
        </section>
      ))}
      <p className="text-sm text-text-muted">
        {withGoals.length === 0 ? 'Nikt nie ma jeszcze celu. ' : ''}Aby ustawić cel, wybierz zawodnika z
        listy.
      </p>
    </>
  )
}
