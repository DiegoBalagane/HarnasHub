import type { MemberDayStatus } from '../../services/dashboardApi'

/** Members who can play that day: declared available, fully or partly. */
export function availableMembers(members: MemberDayStatus[]): MemberDayStatus[] {
  return members.filter(
    (member) =>
      !member.isVacation && (member.status === 'Available' || member.status === 'PartiallyAvailable'),
  )
}

/** Players (coaches aside) who have not declared anything for that day. */
export function unansweredMembers(members: MemberDayStatus[]): MemberDayStatus[] {
  return members.filter((member) => !member.isCoach && !member.isVacation && member.status === 'NotSet')
}

/** "za 5 godzin" style distance to an event starting within two days, or null when it is further or past. */
export function soonLabel(startsAtUtc: string, now: Date): string | null {
  const hours = (new Date(startsAtUtc).getTime() - now.getTime()) / 3_600_000
  if (hours <= 0 || hours >= 48) return null
  if (hours < 1) return 'za chwilę'

  const rounded = Math.round(hours)
  const last = rounded % 10
  const lastTwo = rounded % 100
  const unit =
    rounded === 1
      ? 'godzinę'
      : last >= 2 && last <= 4 && (lastTwo < 12 || lastTwo > 14)
        ? 'godziny'
        : 'godzin'
  return `za ${rounded === 1 ? '' : `${rounded} `}${unit}`
}

/** "Bez spóźnień przez 30 dni" or the counts, in words. */
export function attendanceLabel(lateCount: number, absentCount: number): string {
  if (lateCount === 0 && absentCount === 0) return 'Bez spóźnień przez 30 dni'
  return `Ostatnie 30 dni: spóźnienia ${lateCount}, nieobecności ${absentCount}`
}
