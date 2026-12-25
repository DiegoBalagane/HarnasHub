import { useState } from 'react'
import type { LeagueType } from '../../../services/leaguesApi'
import { useCreateLeague, useDeleteLeague } from '../hooks/useLeagues'
import { leagueTypeLabels, leagueTypes } from '../labels'
import { Icon } from '../../../components/ui/Icon'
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
    <div className="flex flex-col gap-2">
      <div className="flex gap-2">
        <select
          required
          value={value}
          onChange={(event) => onChange(event.target.value)}
          className="flex-1 rounded-md border border-surface-border bg-surface-card px-3 py-2 text-sm outline-none focus:border-control-border"
        >
          <option value="">Wybierz ligę…</option>
          {leagues.map((league) => (
            <option key={league.id} value={league.id}>
              {league.name} — {league.season} ({leagueTypeLabels[league.type]})
            </option>
          ))}
        </select>
        {value && (
          <button
            type="button"
            title="Usuń wybraną ligę"
            onClick={handleDelete}
            disabled={deleteLeague.isPending}
            className="shrink-0 rounded-md border border-surface-border px-2 py-2 text-sm text-text-muted transition hover:border-danger-500 hover:text-danger-400 disabled:opacity-50"
          >
            <Icon name="close" className="h-4 w-4" />
          </button>
        )}
      </div>
      <div className="flex gap-2">
        <input
          placeholder="Nowa liga: nazwa"
          value={newName}
          onChange={(event) => setNewName(event.target.value)}
          className="flex-1 rounded-md border border-surface-border bg-surface-card px-2 py-2 text-sm outline-none focus:border-control-border"
        />
        <input
          placeholder="Sezon (np. 2026 Wiosna)"
          value={newSeason}
          onChange={(event) => setNewSeason(event.target.value)}
          className="w-40 rounded-md border border-surface-border bg-surface-card px-2 py-2 text-sm outline-none focus:border-control-border"
        />
        <select
          value={newType}
          onChange={(event) => setNewType(event.target.value as LeagueType)}
          className="rounded-md border border-surface-border bg-surface-card px-2 py-2 text-sm outline-none focus:border-control-border"
        >
          {leagueTypes.map((type) => (
            <option key={type} value={type}>
              {leagueTypeLabels[type]}
            </option>
          ))}
        </select>
        <button
          type="button"
          onClick={handleCreate}
          disabled={createLeague.isPending || !newName.trim() || !newSeason.trim()}
          className="shrink-0 rounded-md border border-surface-border px-3 py-2 text-sm text-text-muted transition hover:border-control-border disabled:opacity-50"
        >
          + Dodaj
        </button>
      </div>
    </div>
  )
}
