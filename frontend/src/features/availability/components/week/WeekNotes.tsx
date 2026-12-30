import type { MemberWeek } from '../../../../services/availabilityApi'
import { IconButton } from '../../../../components/ui/IconButton'
import { entryFor, parseIsoDate } from '../../weekDates'

const dayFormatter = new Intl.DateTimeFormat('pl-PL', { weekday: 'long', day: 'numeric', month: 'numeric' })

const nameOf = (member: MemberWeek) => member.inGameNickname ?? member.displayName
const dayOf = (date: string) => dayFormatter.format(parseIsoDate(date))

/** Every note of the shown week in full (who, which day, text), readable without opening any cell. */
export function WeekNotes({ members, dates }: { members: MemberWeek[]; dates: string[] }) {
  const notes = dates.flatMap((date) =>
    members.flatMap((member) => {
      const note = entryFor(member, date)?.note
      return note ? [{ key: `${member.userId} ${date}`, who: nameOf(member), date, note }] : []
    }),
  )
  if (notes.length === 0) return null

  return (
    <section aria-labelledby="week-notes-title" className="mt-2 flex flex-col gap-2">
      <h3 id="week-notes-title" className="text-sm font-semibold">
        Notatki w tym tygodniu
      </h3>
      <ul className="flex flex-col divide-y divide-surface-border">
        {notes.map(({ key, who, date, note }) => (
          <li key={key} className="py-2 text-sm">
            <p className="text-xs text-text-muted">
              <span className="font-semibold text-text">{who}</span> · {dayOf(date)}
            </p>
            <p className="break-words whitespace-pre-wrap">{note}</p>
          </li>
        ))}
      </ul>
    </section>
  )
}

/** Full note of one cell the user cannot edit. */
export function NoteView({
  member,
  date,
  onClose,
}: {
  member: MemberWeek
  date: string
  onClose: () => void
}) {
  return (
    <div className="flex w-full flex-col gap-2 rounded-xl bg-surface-card p-3">
      <div className="flex items-center justify-between gap-2">
        <h3 className="min-w-0 text-sm font-medium break-words">
          {nameOf(member)} · {dayOf(date)}
        </h3>
        <IconButton icon="close" label="Zamknij notatkę" onClick={onClose} />
      </div>
      <p className="text-sm break-words whitespace-pre-wrap">{entryFor(member, date)?.note}</p>
    </div>
  )
}
