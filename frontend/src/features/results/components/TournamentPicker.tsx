import { useState } from 'react'
import { useCreateTournament, useDeleteTournament } from '../hooks/useTournaments'
import { Button } from '../../../components/ui/Button'
import { Field } from '../../../components/ui/Field'
import { IconButton } from '../../../components/ui/IconButton'
import { Input, Select } from '../../../components/ui/Input'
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
    <div className="flex min-w-0 flex-col gap-3">
      <div className="flex items-end gap-2">
        <Field label="Turniej" className="flex-1">
          {(control) => (
            <Select {...control} required value={value} onChange={(event) => onChange(event.target.value)}>
              <option value="">Wybierz turniej…</option>
              {tournaments.map((tournament) => (
                <option key={tournament.id} value={tournament.id}>
                  {tournament.name}
                </option>
              ))}
            </Select>
          )}
        </Field>
        {value && (
          <IconButton
            icon="trash"
            label="Usuń wybrany turniej"
            onClick={handleDelete}
            disabled={deleteTournament.isPending}
          />
        )}
      </div>
      <div className="flex gap-2">
        <Input
          aria-label="Nowy turniej"
          placeholder="Nowy turniej"
          value={newName}
          onChange={(event) => setNewName(event.target.value)}
        />
        <Button
          variant="secondary"
          className="shrink-0"
          onClick={handleCreate}
          disabled={createTournament.isPending || !newName.trim()}
        >
          Dodaj
        </Button>
      </div>
    </div>
  )
}
