import { useMemo } from 'react'
import { Card } from '../../../components/ui/Card'
import type { DailyTeamStatus, MemberDayStatus } from '../../../services/dashboardApi'
import { DayStatusBadge } from '../../availability/components/DayStatusBadge'
import { compareSections } from '../../availability/rosterSections'
import { useRoster } from '../../roster/hooks/useRoster'
import { availableMembers, unansweredMembers } from '../today'
import { WeekStrip } from './WeekStrip'

const nameOf = (member: MemberDayStatus) => member.inGameNickname ?? member.displayName

function MemberList({ title, members }: { title: string; members: MemberDayStatus[] }) {
  const sorted = useMemo(() => [...members].sort(compareSections), [members])

  return (
    <div className="min-w-0">
      <p className="mb-1 text-sm text-text-muted">{title}</p>
      <ul className="flex flex-col gap-1">
        {sorted.map((member) => (
          <li key={member.userId} className="flex items-center justify-between gap-2">
            <span className="truncate text-sm">
              {nameOf(member)}
              {member.isCoach && <span className="text-text-muted"> (trener)</span>}
            </span>
            <span className="w-28 shrink-0">
              <DayStatusBadge entry={member} />
            </span>
          </li>
        ))}
      </ul>
    </div>
  )
}

interface SquadCardProps {
  today: DailyTeamStatus
  tomorrow: DailyTeamStatus
  /** Coach/Manager: also names who has not answered. */
  showUnanswered: boolean
}

/** "4 z 5 dostępnych" with avatars; the full lists for today and tomorrow unfold on demand. */
export function SquadCard({ today, tomorrow, showUnanswered }: SquadCardProps) {
  const { data: roster } = useRoster()
  const players = today.members.filter((member) => !member.isCoach)
  const available = availableMembers(players)
  const waiting = unansweredMembers(today.members)
  const avatarOf = (userId: string) => roster?.find((member) => member.id === userId)?.avatarUrl

  if (today.members.length === 0) return null

  return (
    <Card className="flex flex-col gap-2" aria-labelledby="squad-title">
      <h2 id="squad-title" className="font-semibold">
        Skład dziś: {available.length} z {players.length} dostępnych
      </h2>
      <ul aria-label="Dostępni dziś" className="flex flex-wrap gap-1">
        {available.map((member) => {
          const avatar = avatarOf(member.userId)
          return (
            <li key={member.userId} title={nameOf(member)}>
              {avatar ? (
                <img src={avatar} alt={nameOf(member)} className="h-8 w-8 rounded-full" />
              ) : (
                <span
                  role="img"
                  aria-label={nameOf(member)}
                  className="flex h-8 w-8 items-center justify-center rounded-full bg-surface-raised text-xs font-medium"
                >
                  {[...nameOf(member)].slice(0, 2).join('')}
                </span>
              )}
            </li>
          )
        })}
      </ul>
      {showUnanswered && waiting.length > 0 && (
        <p className="text-sm text-warning-300">
          Bez odpowiedzi: {waiting.length} ({waiting.map(nameOf).join(', ')})
        </p>
      )}
      <details>
        <summary className="flex min-h-11 cursor-pointer items-center text-sm text-text-muted underline">
          Pokaż, kto gra dziś i jutro
        </summary>
        <div className="grid gap-4 sm:grid-cols-2">
          <MemberList title="Dzisiaj" members={today.members} />
          <MemberList title="Jutro" members={tomorrow.members} />
        </div>
      </details>
      <WeekStrip />
    </Card>
  )
}
