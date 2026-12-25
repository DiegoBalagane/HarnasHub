import { useState } from 'react'
import { useCreateTournament, useDeleteTournament } from '../hooks/useTournaments'
import { Icon } from '../../../components/ui/Icon'
import { confirmAction } from '../../../components/confirmAction'

interface TournamentPickerProps {
  tournaments: { id: string; name: string }[]
  value: string
  onChange: (tournamentId: string) => void
}

/** Selects an existing tournament to group a result under, creates a new one inline, or deletes the selected one. */
export function TournamentPicker({ tournaments, value, onChange }: TournamentPickerProps) {
  const [newName, setNewName] = useState('')
  const createTournament = useCreateTournament()
  const deleteTournament = useDeleteTournament()

  function handleCreate() {
    if (!newName.trim()) return
    createTournament.mutate(newName, {
      onSuccess: (tournament) => {
        onChange(tournament.id)
        setNewName('')
      },
    })
  }

  async function handleDelete() {
    if (!value) return
    const tournament = tournaments.find((candidate) => candidate.id === value)
    if (!tournament) return
    if (
      !(await confirmAction({
        title: 'Usunąć turniej?',
        message: `Turniej „${tournament.name}” zniknie. Wyniki w nim zostaną, ale bez grupowania.`,
      }))
    )
      return
    deleteTournament.mutate(value, { onSuccess: () => onChange('') })
  }

  return (
    <div className="flex gap-2">
      <select
        required
        value={value}
        onChange={(event) => onChange(event.target.value)}
        className="flex-1 rounded-md border border-surface-border bg-surface-card px-3 py-2 text-sm outline-none focus:border-control-border"
      >
        <option value="">Wybierz turniej…</option>
        {tournaments.map((tournament) => (
          <option key={tournament.id} value={tournament.id}>
            {tournament.name}
          </option>
        ))}
      </select>
      {value && (
        <button
          type="button"
          title="Usuń wybrany turniej"
          onClick={handleDelete}
          disabled={deleteTournament.isPending}
          className="shrink-0 rounded-md border border-surface-border px-2 py-2 text-sm text-text-muted transition hover:border-danger-500 hover:text-danger-400 disabled:opacity-50"
        >
          <Icon name="close" className="h-4 w-4" />
        </button>
      )}
      <input
        placeholder="Nowy turniej"
        value={newName}
        onChange={(event) => setNewName(event.target.value)}
        className="w-40 rounded-md border border-surface-border bg-surface-card px-2 py-2 text-sm outline-none focus:border-control-border"
      />
      <button
        type="button"
        onClick={handleCreate}
        disabled={createTournament.isPending || !newName.trim()}
        className="shrink-0 rounded-md border border-surface-border px-3 py-2 text-sm text-text-muted transition hover:border-control-border disabled:opacity-50"
      >
        + Dodaj
      </button>
    </div>
  )
}
