import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { renderHook, waitFor } from '@testing-library/react'
import type { ReactNode } from 'react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { calendarApi, type CalendarEvent } from '../../../services/calendarApi'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { useEventNeedsAnswer } from './useEventNeedsAnswer'

const wrapper = ({ children }: { children: ReactNode }) => (
  <QueryClientProvider client={new QueryClient()}>{children}</QueryClientProvider>
)

const eventIn = (hours: number) =>
  ({ id: 'e1', startsAtUtc: new Date(Date.now() + hours * 3_600_000).toISOString() }) as CalendarEvent

function answerIs(status: 'NotSet' | 'Available') {
  useAuthStore.setState({ userId: 'me' })
  return vi
    .spyOn(calendarApi, 'getEventAvailability')
    .mockResolvedValue([{ userId: 'me', displayName: 'Ja', inGameNickname: null, status }])
}

describe('useEventNeedsAnswer', () => {
  afterEach(() => vi.restoreAllMocks())

  it('names the distance while a close event has no answer', async () => {
    answerIs('NotSet')
    const { result } = renderHook(() => useEventNeedsAnswer(eventIn(5)), { wrapper })

    await waitFor(() => expect(result.current).toBe('za 5 godzin'))
  })

  it('is silent once answered', async () => {
    const request = answerIs('Available')
    const { result } = renderHook(() => useEventNeedsAnswer(eventIn(5)), { wrapper })

    await waitFor(() => expect(request).toHaveBeenCalled())
    expect(result.current).toBeNull()
  })

  it('asks nothing about an event further than two days away', () => {
    const request = answerIs('NotSet')
    const { result } = renderHook(() => useEventNeedsAnswer(eventIn(72)), { wrapper })

    expect(result.current).toBeNull()
    expect(request).not.toHaveBeenCalled()
  })
})
