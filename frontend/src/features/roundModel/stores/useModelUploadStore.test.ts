import { beforeEach, describe, expect, it, vi } from 'vitest'
import { MODEL_UPLOAD } from '../../../constants'
import { ApiError } from '../../../services/apiClient'
import { jobsApi } from '../../../services/jobsApi'
import { modelApi } from '../../../services/modelApi'
import * as uploads from '../../../services/opponentDemosApi'
import { resultsApi } from '../../../services/resultsApi'
import { useModelUploadStore } from './useModelUploadStore'

const files = (count: number) => Array.from({ length: count }, (_, i) => new File(['x'], `demo${i}.dem`))
const statuses = () => useModelUploadStore.getState().items.map((item) => item.status)
const enqueue = (count: number) =>
  useModelUploadStore.getState().enqueue(files(count), '2026-05-01T12:00:00Z', 'HLTV')

function finishedJob(result: object, status = 'Succeeded', error: string | null = null) {
  return { status, result, error, progress: 100 } as never
}

describe('useModelUploadStore', () => {
  beforeEach(() => {
    vi.useFakeTimers()
    vi.restoreAllMocks()
    useModelUploadStore.setState({ items: [] })
    vi.spyOn(resultsApi, 'presignDemoUpload').mockResolvedValue({ uploadUrl: 'u', objectKey: 'demos/a' })
    vi.spyOn(uploads, 'uploadWithProgress').mockResolvedValue()
    vi.spyOn(modelApi, 'analyzeDemo').mockResolvedValue({ jobId: 'job' })
  })

  it('sends at most two files at once and keeps at most eight unfinished', async () => {
    let uploading = 0
    let most = 0
    vi.spyOn(uploads, 'uploadWithProgress').mockImplementation(async () => {
      most = Math.max(most, ++uploading)
      await new Promise((resolve) => setTimeout(resolve, 100))
      uploading--
    })
    vi.spyOn(jobsApi, 'getJob').mockResolvedValue({ status: 'Running', progress: 50 } as never)

    enqueue(12)
    await vi.advanceTimersByTimeAsync(2_000)

    expect(most).toBe(MODEL_UPLOAD.concurrentUploads)
    expect(statuses().filter((status) => status === 'analysing')).toHaveLength(MODEL_UPLOAD.maxActiveFiles)
    expect(statuses().filter((status) => status === 'queued')).toHaveLength(4)

    vi.spyOn(jobsApi, 'getJob').mockResolvedValue(finishedJob({ demo: {}, duplicateReason: null }))
    await vi.advanceTimersByTimeAsync(10_000)

    expect(statuses()).toEqual(Array(12).fill('done'))
  })

  it('marks duplicates and failed analyses with their reason', async () => {
    vi.spyOn(jobsApi, 'getJob')
      .mockResolvedValueOnce(finishedJob({ demo: null, duplicateReason: 'Ten plik jest już dodany.' }))
      .mockResolvedValueOnce(finishedJob({}, 'Failed', 'Nowsza wersja CS2.'))

    enqueue(2)
    await vi.advanceTimersByTimeAsync(5_000)

    expect(useModelUploadStore.getState().items.map((item) => [item.status, item.message])).toEqual([
      ['duplicate', 'Ten plik jest już dodany.'],
      ['error', 'Nowsza wersja CS2.'],
    ])
  })

  it('waits and repeats a request refused by a server limit', async () => {
    const analyze = vi
      .spyOn(modelApi, 'analyzeDemo')
      .mockRejectedValueOnce(new ApiError(429, 'Zbyt wiele żądań'))
      .mockResolvedValue({ jobId: 'job' })
    vi.spyOn(jobsApi, 'getJob').mockResolvedValue(finishedJob({ demo: {}, duplicateReason: null }))

    enqueue(1)
    await vi.advanceTimersByTimeAsync(MODEL_UPLOAD.retryDelayMs + 5_000)

    expect(analyze).toHaveBeenCalledTimes(2)
    expect(statuses()).toEqual(['done'])
  })
})
