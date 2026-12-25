import { useState } from 'react'
import type { LeagueType } from '../../../services/leaguesApi'
import { useCreateLeague, useDeleteLeague } from '../hooks/useLeagues'
import { leagueTypeLabels, leagueTypes } from '../labels'
import { Button } from '../../../components/ui/Button'
import { Field } from '../../../components/ui/Field'
import { IconButton } from '../../../components/ui/IconButton'
import { Input, Select } from '../../../components/ui/Input'
import { confirmAction } from '../../../components/confirmAction'

interface LeaguePickerProps {
  leagues: { id: string; name: string; season: string; type: LeagueType }[]
  value: string
  onChange: (leagueId: string) => void
}

/** Selects an existing league season to group a result under, creates a new one inline, or deletes the selected one. */
export function LeaguePicker({ leagues, value, onChange }: LeaguePickerProps) {
  const [newName, setNewName] = useState('')
  const [newSeason, setNewSeason] = useState('')
  const [newType, setNewType] = useState<LeagueType>('Online')
  const createLeague = useCreateLeague()
  const deleteLeague = useDeleteLeague()

  function handleCreate() {
    if (!newName.trim() || !newSeason.trim()) return
    createLeague.mutate(
      { name: newName, season: newSeason, type: newType },
      {
        onSuccess: (league) => {
          onChange(league.id)
          setNewName('')
          setNewSeason('')
        },
      },
    )
  }

  async function handleDelete() {
    if (!value) return
    const league = leagues.find((candidate) => candidate.id === value)
    if (!league) return
    if (
      !(await confirmAction({
        title: 'Usunąć ligę?',
        message: `Liga „${league.name} — ${league.season}” zniknie. Wyniki w niej zostaną, ale bez grupowania.`,
      }))
    )
      return
    deleteLeague.mutate(value, { onSuccess: () => onChange('') })
  }

  return (
    <div className="flex min-w-0 flex-col gap-3">
      <div className="flex items-end gap-2">
        <Field label="Liga" className="flex-1">
          {(control) => (
            <Select {...control} required value={value} onChange={(event) => onChange(event.target.value)}>
              <option value="">Wybierz ligę…</option>
              {leagues.map((league) => (
                <option key={league.id} value={league.id}>
                  {league.name} — {league.season} ({leagueTypeLabels[league.type]})
                </option>
              ))}
            </Select>
          )}
        </Field>
        {value && (
          <IconButton
            icon="trash"
            label="Usuń wybraną ligę"
            onClick={handleDelete}
            disabled={deleteLeague.isPending}
          />
        )}
      </div>
      <div className="grid gap-2 sm:grid-cols-2">
        <Input
          aria-label="Nowa liga: nazwa"
          placeholder="Nowa liga: nazwa"
          value={newName}
          onChange={(event) => setNewName(event.target.value)}
        />
        <Input
          aria-label="Sezon"
          placeholder="Sezon (np. 2026 Wiosna)"
          value={newSeason}
          onChange={(event) => setNewSeason(event.target.value)}
        />
        <Select
          aria-label="Typ ligi"
          value={newType}
          onChange={(event) => setNewType(event.target.value as LeagueType)}
        >
          {leagueTypes.map((type) => (
            <option key={type} value={type}>
              {leagueTypeLabels[type]}
            </option>
          ))}
        </Select>
        <Button
          variant="secondary"
          onClick={handleCreate}
          disabled={createLeague.isPending || !newName.trim() || !newSeason.trim()}
        >
          Dodaj ligę
        </Button>
      </div>
    </div>
  )
}
