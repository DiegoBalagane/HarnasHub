import { act, renderHook } from '@testing-library/react'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import type { ReactNode } from 'react'
import { describe, expect, it, vi } from 'vitest'
import { opponentDemosApi } from '../../../services/opponentDemosApi'
import { useUploadOpponentDemos } from './useOpponentDemos'

const wrapper = ({ children }: { children: ReactNode }) => (
  <QueryClientProvider client={new QueryClient()}>{children}</QueryClientProvider>
)

describe('useUploadOpponentDemos', () => {
  it('sends the same file again on retry', async () => {
    const send = vi
      .spyOn(opponentDemosApi, 'uploadAndAnalyze')
      .mockRejectedValueOnce(new Error('Serwer nie odpowiada.'))
      .mockResolvedValue({ jobId: 'job' })
    const file = new File(['x'], 'mecz.dem')
    const { result } = renderHook(() => useUploadOpponentDemos('Rywal'), { wrapper })

    await act(() => result.current.upload([file]))
    expect(result.current.items[0]).toMatchObject({ status: 'error', message: 'Serwer nie odpowiada.' })

    await act(() => result.current.retry(result.current.items[0].id))

    expect(send).toHaveBeenLastCalledWith('Rywal', file, expect.any(Function))
    expect(result.current.items[0]).toMatchObject({ status: 'analysing', jobId: 'job' })
    expect(result.current.items[0].message).toBeUndefined()
  })
})
