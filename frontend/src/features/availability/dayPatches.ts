import type {
  DayStatusView,
  SetDayAvailabilityPayload,
  WeekAvailability,
} from '../../services/availabilityApi'
import type { DashboardSummary, DailyTeamStatus } from '../../services/dashboardApi'
import type { OptimisticPatch } from '../../services/optimistic'

type StatusFields = Pick<DayStatusView, 'status' | 'from' | 'to' | 'note'>

const toServerTime = (time: string | null) => (time === null ? null : `${time}:00`)

function mapWeek(
  data: WeekAvailability,
  userId: string | null,
  date: string,
  change: (day: StatusFields) => StatusFields,
): WeekAvailability {
  return {
    ...data,
    members: data.members.map((member) =>
      member.userId !== userId
        ? member
        : {
            ...member,
            days: member.days.map((day) => (day.date === date ? { ...day, ...change(day) } : day)),
          },
    ),
  }
}

function mapDashboard(
  data: DashboardSummary,
  userId: string | null,
  date: string,
  change: (member: StatusFields) => StatusFields,
): DashboardSummary {
  const day = (value: DailyTeamStatus): DailyTeamStatus =>
    value.date !== date
      ? value
      : {
          ...value,
          members: value.members.map((member) =>
            member.userId === userId ? { ...member, ...change(member) } : member,
          ),
        }
  return { ...data, today: day(data.today), tomorrow: day(data.tomorrow) }
}

const pick = ({ status, from, to, note }: StatusFields): StatusFields => ({ status, from, to, note })

/** Optimistic changes of the weekly grid and the dashboard for one declared day. */
export function dayPatches(payload: SetDayAvailabilityPayload, userId: string | null): OptimisticPatch[] {
  const { date } = payload
  const declared: StatusFields = {
    status: payload.status,
    from: toServerTime(payload.availableFromLocal),
    to: toServerTime(payload.availableToLocal),
    note: payload.note,
  }

  return [
    {
      queryKey: ['availability', 'week'],
      apply: (data: WeekAvailability) => mapWeek(data, userId, date, () => declared),
      restore: (current: WeekAvailability, base: WeekAvailability) => {
        const previous = base.members
          .find((member) => member.userId === userId)
          ?.days.find((day) => day.date === date)
        return previous ? mapWeek(current, userId, date, () => pick(previous)) : current
      },
    },
    {
      queryKey: ['dashboard'],
      apply: (data: DashboardSummary) => mapDashboard(data, userId, date, () => declared),
      restore: (current: DashboardSummary, base: DashboardSummary) => {
        const previous = [base.today, base.tomorrow]
          .find((day) => day.date === date)
          ?.members.find((member) => member.userId === userId)
        return previous ? mapDashboard(current, userId, date, () => pick(previous)) : current
      },
    },
  ]
}
