import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { UPLOAD_TIMEOUTS } from '../constants'
import { apiClient } from './apiClient'
import { uploadWithProgress } from './opponentDemosApi'
import { NO_RESPONSE_MESSAGE, STALLED_UPLOAD_MESSAGE } from './uploadWatchdog'
import { xhrFetch } from './xhrFetch'

/** An XMLHttpRequest that does nothing until the test drives it. */
class SilentXhr {
  static last: SilentXhr
  upload: { onprogress?: (event: ProgressEvent) => void; onload?: () => void } = {}
  onload?: () => void
  onerror?: () => void
  onabort?: () => void
  status = 200
  responseText = '{}'
  withCredentials = false
  aborted = false

  constructor() {
    SilentXhr.last = this
  }
  open() {}
  setRequestHeader() {}
  getAllResponseHeaders() {
    return ''
  }
  send() {}
  abort() {
    this.aborted = true
    this.onabort?.()
  }
  progress(loaded: number) {
    this.upload.onprogress?.({ lengthComputable: true, loaded, total: 100 } as ProgressEvent)
  }
}

const transports = [
  {
    name: 'xhrFetch',
    start: () => xhrFetch('/x', { headers: {}, body: new FormData() }, () => undefined),
  },
  {
    name: 'uploadWithProgress',
    start: () => uploadWithProgress('/x', new Blob(['demo']), () => undefined),
  },
]

describe.each(transports)('$name watchdog', ({ start }) => {
  beforeEach(() => {
    vi.useFakeTimers()
    vi.stubGlobal('XMLHttpRequest', SilentXhr)
  })
  afterEach(() => {
    vi.useRealTimers()
    vi.unstubAllGlobals()
  })

  /** Keeps the outcome without leaving a rejection unhandled. */
  function follow() {
    const outcome: { error?: Error; done: boolean } = { done: false }
    start().then(
      () => (outcome.done = true),
      (error: Error) => (outcome.error = error),
    )
    return outcome
  }

  it('gives up when no data moves', async () => {
    const outcome = follow()
    SilentXhr.last.progress(10)

    await vi.advanceTimersByTimeAsync(UPLOAD_TIMEOUTS.stallMs + 1)

    expect(outcome.error?.message).toBe(STALLED_UPLOAD_MESSAGE)
    expect(SilentXhr.last.aborted).toBe(true)
  })

  it('lets a slow upload take as long as it keeps moving', async () => {
    const outcome = follow()

    for (let sent = 1; sent <= 30; sent++) {
      await vi.advanceTimersByTimeAsync(UPLOAD_TIMEOUTS.stallMs - 1_000)
      SilentXhr.last.progress(sent)
    }
    SilentXhr.last.upload.onload?.()
    SilentXhr.last.onload?.()
    await vi.advanceTimersByTimeAsync(0)

    expect(outcome.done).toBe(true)
    expect(SilentXhr.last.aborted).toBe(false)
  })

  it('gives up when the server never answers a sent file', async () => {
    const outcome = follow()
    SilentXhr.last.progress(100)
    SilentXhr.last.upload.onload?.()

    await vi.advanceTimersByTimeAsync(UPLOAD_TIMEOUTS.stallMs + 1)
    expect(outcome.error).toBeUndefined()
    await vi.advanceTimersByTimeAsync(UPLOAD_TIMEOUTS.responseMs)

    expect(outcome.error?.message).toBe(NO_RESPONSE_MESSAGE)
    expect(SilentXhr.last.aborted).toBe(true)
  })
})

describe('requests that start an analysis', () => {
  afterEach(() => vi.unstubAllGlobals())

  it('explain a server that does not answer in time', async () => {
    const controller = new AbortController()
    const timeout = vi.spyOn(AbortSignal, 'timeout').mockReturnValue(controller.signal)
    vi.stubGlobal(
      'fetch',
      (_url: string, init: RequestInit) =>
        new Promise((_resolve, reject) => {
          init.signal?.addEventListener('abort', () => reject(new DOMException('timed out', 'TimeoutError')))
        }),
    )

    const request = apiClient.post('/x', {}, UPLOAD_TIMEOUTS.requestMs)
    controller.abort()

    await expect(request).rejects.toThrow(NO_RESPONSE_MESSAGE)
    expect(timeout).toHaveBeenCalledWith(UPLOAD_TIMEOUTS.requestMs)
    timeout.mockRestore()
  })
})
