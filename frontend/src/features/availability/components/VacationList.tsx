import { useState } from 'react'
import { Icon } from '../../../components/ui/Icon'
import { ListRow } from '../../../components/ui/Card'
import { Menu } from '../../../components/ui/Menu'
import { SectionError, SectionLoading } from '../../../components/ui/SectionStates'
import { availabilityApi } from '../../../services/availabilityApi'
import { useDeferredDelete, useHiddenIds } from '../../../services/deferredDelete'
import { useVacations } from '../hooks/useAvailability'
import { parseIsoDate, toIsoDate } from '../weekDates'
import { VacationEditRow } from './VacationEditRow'

const dateFormatter = new Intl.DateTimeFormat('pl-PL', { dateStyle: 'medium' })

/** The signed-in user's upcoming and ongoing time off, with edit and undoable delete under "…". */
export function VacationList() {
  const { data: vacations, isPending, isError } = useVacations()
  const hidden = useHiddenIds((state) => state.ids)
  const remove = useDeferredDelete({
    remove: (id) => availabilityApi.deleteVacation(id),
    invalidate: [['availability'], ['dashboard']],
    errorMessage: 'Nie udało się usunąć urlopu.',
  })
  const [editingId, setEditingId] = useState<string | null>(null)

  if (isPending) return <SectionLoading label="Ładowanie urlopów…" />
  if (isError) return <SectionError message="Nie udało się pobrać urlopów." />

  const today = toIsoDate(new Date())
  const upcoming = vacations.filter((vacation) => vacation.endDate >= today && !hidden.has(vacation.id))

  if (upcoming.length === 0) return <p className="text-text-muted">Brak zaplanowanych urlopów.</p>

  return (
    <ul className="flex w-full flex-col gap-2">
      {upcoming.map((vacation) =>
        editingId === vacation.id ? (
          <VacationEditRow key={vacation.id} vacation={vacation} onDone={() => setEditingId(null)} />
        ) : (
          <li key={vacation.id}>
            <ListRow
              leading={<Icon name="suitcase" className="h-5 w-5 shrink-0 text-status-vacation" />}
              title={`${dateFormatter.format(parseIsoDate(vacation.startDate))} – ${dateFormatter.format(parseIsoDate(vacation.endDate))}`}
              description={vacation.reason}
              actions={
                <Menu
                  label="Więcej: urlop"
                  items={[
                    { label: 'Edytuj', icon: 'edit', onSelect: () => setEditingId(vacation.id) },
                    {
                      label: 'Usuń',
                      icon: 'trash',
                      danger: true,
                      onSelect: () => remove(vacation.id, 'Usunięto urlop.'),
                    },
                  ]}
                />
              }
            />
          </li>
        ),
      )}
    </ul>
  )
}
