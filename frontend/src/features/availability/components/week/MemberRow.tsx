import React from 'react'
import type { MemberWeek } from '../../../../services/availabilityApi'
import { entryFor } from '../../weekDates'
import { AvailabilityPill } from './AvailabilityPill'
import { Icon } from '../../../../components/ui/Icon'

/** Props shared by every row renderer (grid and coach footer). */
export interface RowShared {
  dates: string[]
  currentUserId: string | null
  canEditDate: (date: string) => boolean
  /** Cell whose popover is open. */
  activeCell: { userId: string; date: string } | null
  onCellOpen: (userId: string, date: string, rect: DOMRect) => void
  /** Opens the bulk "set for the week" dialog; the button shows only on the own row and only when given. */
  onBulk?: () => void
}

interface MemberRowProps extends RowShared {
  member: MemberWeek
  /** Draws a thin divider above the row (section change). */
  divider: boolean
}

/** One player: name cell followed by one availability pill per visible day (cells flow into the parent grid, which sizes the rows). */
export const MemberRow = React.memo(function MemberRow({
  member,
  divider,
  dates,
  currentUserId,
  canEditDate,
  activeCell,
  onCellOpen,
  onBulk,
}: MemberRowProps) {
  const mine = member.userId === currentUserId
  const name = member.inGameNickname ?? member.displayName
  const rowTone = mine ? 'bg-primary-500/5' : ''
  const border = divider ? 'border-t border-surface-border' : ''

  return (
    <>
      <div
        className={`sticky left-0 z-10 flex items-center gap-1.5 truncate rounded-l-md bg-surface-card px-2 text-sm ${rowTone} ${border} ${
          mine ? 'border-l-2 border-l-primary-500' : ''
        }`}
      >
        <span
          title={mine ? `${name} (Ty)` : name}
          className={`min-w-0 truncate ${mine ? 'font-semibold text-white' : 'text-text-muted'}`}
        >
          {name}
        </span>
        {/* "Ty" is already the gold left edge; markers are icons with tooltips so the nickname keeps the room. */}
        {member.hiddenFromCalendar && (
          <span
            className="shrink-0 text-xs text-text-subtle"
            title="Manager ukrył Cię w kalendarzu — widzisz tylko Ty"
            aria-label="ukryty w kalendarzu"
          >
            <Icon name="eyeOff" className="h-4 w-4" />
          </span>
        )}
        {mine && onBulk && (
          <button
            type="button"
            aria-label="Ustaw dla tygodnia…"
            title="Ustaw dla tygodnia…"
            onClick={onBulk}
            className="ml-auto shrink-0 rounded px-1 text-xs text-text-muted hover:bg-surface-raised hover:text-primary-300"
          >
            <Icon name="edit" className="h-4 w-4" />
          </button>
        )}
      </div>
      {dates.map((date) => (
        <div key={date} className={`flex items-center px-0.5 py-0.5 ${rowTone} ${border}`}>
          <AvailabilityPill
            entry={entryFor(member, date)}
            name={`${name} ${date}`}
            mine={mine}
            editable={mine && canEditDate(date)}
            active={activeCell?.userId === member.userId && activeCell.date === date}
            onOpen={(rect) => onCellOpen(member.userId, date, rect)}
          />
        </div>
      ))}
    </>
  )
})
