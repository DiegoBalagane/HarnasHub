import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { act, renderHook } from '@testing-library/react'
import type { ReactNode } from 'react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { useToastStore } from '../components/ui/toastStore'
import { UI_TIMINGS } from '../constants'
import { useDeferredDelete, useHiddenIds } from './deferredDelete'

const wrapper = ({ children }: { children: ReactNode }) => (
  <QueryClientProvider client={new QueryClient()}>{children}</QueryClientProvider>
)

function setup() {
  const remove = vi.fn(async () => {})
  const { result } = renderHook(() => useDeferredDelete({ remove, invalidate: [], errorMessage: 'x' }), {
    wrapper,
  })
  act(() => result.current('1', 'Usunięto.'))
  return remove
}

describe('useDeferredDelete', () => {
  beforeEach(() => vi.useFakeTimers())
  afterEach(() => {
    vi.useRealTimers()
    useToastStore.setState({ toasts: [] })
  })

  it('hides at once and deletes only after the undo window', async () => {
    const remove = setup()

    expect(useHiddenIds.getState().ids.has('1')).toBe(true)
    expect(remove).not.toHaveBeenCalled()

    await act(() => vi.advanceTimersByTimeAsync(UI_TIMINGS.undoToastMs))
    expect(remove).toHaveBeenCalledWith('1')
  })

  it('sends at once when the page is left, and only once', async () => {
    const remove = setup()

    await act(async () => {
      window.dispatchEvent(new Event('pagehide'))
    })
    expect(remove).toHaveBeenCalledWith('1')
    expect(useToastStore.getState().toasts).toHaveLength(0)

    await act(() => vi.advanceTimersByTimeAsync(UI_TIMINGS.undoToastMs))
    expect(remove).toHaveBeenCalledTimes(1)
  })

  it('sends nothing after "Cofnij"', async () => {
    const remove = setup()

    act(() => useToastStore.getState().toasts.at(-1)?.onUndo?.())
    await act(() => vi.advanceTimersByTimeAsync(UI_TIMINGS.undoToastMs))

    expect(remove).not.toHaveBeenCalled()
    expect(useHiddenIds.getState().ids.has('1')).toBe(false)
  })
})
