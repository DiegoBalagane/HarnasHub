import type { DayEntry } from '../../../services/availabilityApi'
import { IconButton } from '../../../components/ui/IconButton'
import { parseIsoDate } from '../weekDates'
import { DayChoice } from './DayChoice'

const dateFormatter = new Intl.DateTimeFormat('pl-PL', { dateStyle: 'full' })

interface DayAvailabilityEditorProps {
  /** Day being edited, as yyyy-MM-dd. */
  date: string
  /** Current entry for that day. */
  entry: DayEntry | undefined
  onClose: () => void
}

/** Editor of one of the current user's days, opened from a cell of the team grid. */
export function DayAvailabilityEditor({ date, entry, onClose }: DayAvailabilityEditorProps) {
  return (
    <div className="flex w-full flex-col gap-3 rounded-xl bg-surface-card p-3">
      <div className="flex items-center justify-between gap-2">
        <h3 className="text-sm font-medium">{dateFormatter.format(parseIsoDate(date))}</h3>
        {/* The phone sheet has its own close button; only the desktop popover needs this one. */}
        <IconButton icon="close" label="Zamknij edycję" onClick={onClose} className="max-lg:hidden" />
      </div>
      <DayChoice date={date} entry={entry} label="Dostępność" size="sm" alwaysShowHours />
    </div>
  )
}
