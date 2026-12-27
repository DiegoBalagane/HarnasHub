import type { ReactNode } from 'react'
import { SectionError, SectionLoading } from '../../../components/ui/SectionStates'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { SteamConnectBanner } from '../../roster/components/SteamConnectBanner'
import { useTeamTrend } from '../../stats/hooks/useStats'
import { useDashboard } from '../hooks/useDashboard'
import { useEventNeedsAnswer } from '../hooks/useEventNeedsAnswer'
import { EventAnswerAlert } from './EventAnswerAlert'
import { AttentionCard } from './AttentionCard'
import { MyTasksCard } from './MyTasksCard'
import { NextEventCard } from './NextEventCard'
import { FormCard, LastMatchCard } from './ResultCards'
import { SquadCard } from './SquadCard'
import { TodayAvailability } from './TodayAvailability'

// On phones the two columns dissolve (`contents`) and `order-*` puts the blocks in one reading order.
const columnClass = 'contents xl:flex xl:min-w-0 xl:flex-col xl:gap-4'

function Slot({ order, children }: { order: string; children: ReactNode }) {
  return <div className={`min-w-0 empty:hidden ${order}`}>{children}</div>
}

/** The "Dzisiaj" screen: own answer first, then the next event, tasks, squad, last match and form. */
export function DashboardSummary() {
  const { data, isPending, isError } = useDashboard()
  const { data: trend } = useTeamTrend()
  const isCoach = useIsCoachOrManager()
  const latest = trend?.[trend.length - 1] ?? null
  const nextEvent = data?.nextEvent ?? null
  const nextMatch = data?.nextMatch?.opponent ? data.nextMatch : null
  const answerSoon = useEventNeedsAnswer(nextEvent)
  // The warning already names the event, so its card steps below the tasks to keep them on screen.
  const eventOrder = answerSoon ? 'order-5' : 'order-3'

  return (
    <div className="flex w-full flex-col gap-3 xl:grid xl:gap-4 xl:grid-cols-12 xl:items-start">
      <div className={`${columnClass} xl:col-span-8`}>
        <Slot order="order-1">
          {nextEvent && answerSoon && (
            <EventAnswerAlert key={nextEvent.id} event={nextEvent} soon={answerSoon} />
          )}
        </Slot>
        <Slot order="order-2">
          <TodayAvailability />
        </Slot>
        <Slot order={eventOrder}>
          {isPending && <SectionLoading label="Ładowanie podsumowania…" />}
          {isError && <SectionError message="Nie udało się pobrać podsumowania." />}
          {nextEvent && <NextEventCard event={nextEvent} />}
        </Slot>
        <Slot order={eventOrder}>
          {nextMatch && nextMatch.id !== nextEvent?.id && <NextEventCard event={nextMatch} isLaterMatch />}
        </Slot>
        <Slot order="order-6">
          <SteamConnectBanner />
        </Slot>
        <Slot order="order-5">
          {data && <SquadCard today={data.today} tomorrow={data.tomorrow} showUnanswered={isCoach} />}
        </Slot>
      </div>
      <div className={`${columnClass} xl:col-span-4`}>
        <Slot order="order-3">
          {isCoach && data && <AttentionCard nextEvent={nextEvent} nextMatch={nextMatch} />}
        </Slot>
        <Slot order="order-4">
          <MyTasksCard />
        </Slot>
        <Slot order="order-5">{data?.lastMatch && <LastMatchCard match={data.lastMatch} />}</Slot>
        <Slot order="order-5">{data && <FormCard summary={data} latest={latest} />}</Slot>
      </div>
    </div>
  )
}
