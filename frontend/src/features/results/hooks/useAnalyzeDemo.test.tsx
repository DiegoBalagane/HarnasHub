import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { act, renderHook, waitFor } from '@testing-library/react'
import type { ReactNode } from 'react'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { jobsApi } from '../../../services/jobsApi'
import { resultsApi } from '../../../services/resultsApi'
import { useJobStore } from '../../jobs/stores/useJobStore'
import { ANALYZE_DEMO_SLOT, useAnalyzeDemo } from './useResults'

function wrapper({ children }: { children: ReactNode }) {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false } } })
  return <QueryClientProvider client={client}>{children}</QueryClientProvider>
}

const demo = new File(['x'], 'match.dem')

describe('useAnalyzeDemo', () => {
  beforeEach(() => {
    vi.restoreAllMocks()
    useJobStore.setState({ jobsBySlot: {}, handledJobIds: {} })
  })

  it('stops the analysis on the server when it is abandoned', async () => {
    vi.spyOn(resultsApi, 'analyzeDemo').mockResolvedValue({ jobId: 'job-1' })
    vi.spyOn(jobsApi, 'getJob').mockResolvedValue({ status: 'Running', progress: 10 } as never)
    const cancelJob = vi.spyOn(jobsApi, 'cancelJob').mockResolvedValue(undefined)
    const { result } = renderHook(() => useAnalyzeDemo(), { wrapper })

    act(() => result.current.start(demo))
    await waitFor(() => expect(useJobStore.getState().jobsBySlot[ANALYZE_DEMO_SLOT]).toBe('job-1'))
    act(() => result.current.cancel())

    expect(cancelJob).toHaveBeenCalledWith('job-1')
    expect(useJobStore.getState().jobsBySlot[ANALYZE_DEMO_SLOT]).toBeUndefined()
  })

  it('offers to run a failed upload again with the same file', async () => {
    const upload = vi.spyOn(resultsApi, 'analyzeDemo').mockRejectedValue(new Error('Brak połączenia'))
    const { result } = renderHook(() => useAnalyzeDemo(), { wrapper })

    act(() => result.current.start(demo))
    await waitFor(() => expect(result.current.retry).toBeDefined())
    act(() => result.current.retry?.())

    await waitFor(() => expect(upload).toHaveBeenCalledTimes(2))
    expect(upload.mock.calls[1][0]).toBe(demo)
  })
})
