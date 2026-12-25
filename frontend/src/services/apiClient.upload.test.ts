import { afterEach, describe, expect, it, vi } from 'vitest'
import { ApiError, apiClient } from './apiClient'

/** Answers every request with the given status and body after reporting half of the upload. */
function stubXhr(status: number, body: string) {
  class FakeXhr {
    upload: { onprogress?: (event: ProgressEvent) => void } = {}
    onload?: () => void
    status = status
    responseText = body
    withCredentials = false
    open() {}
    setRequestHeader() {}
    getAllResponseHeaders() {
      return 'content-type: application/json\r\n'
    }
    send() {
      this.upload.onprogress?.({ lengthComputable: true, loaded: 1, total: 2 } as ProgressEvent)
      this.onload?.()
    }
  }
  vi.stubGlobal('XMLHttpRequest', FakeXhr)
}

describe('apiClient.postForm with upload progress', () => {
  afterEach(() => vi.unstubAllGlobals())

  it('reports progress and parses the answer', async () => {
    stubXhr(202, '{"jobId":"j1"}')
    const onProgress = vi.fn()

    await expect(apiClient.postForm('/x', new FormData(), onProgress)).resolves.toEqual({ jobId: 'j1' })
    expect(onProgress).toHaveBeenCalledWith(0.5)
  })

  it('turns a validation problem into ApiError like fetch does', async () => {
    stubXhr(400, '{"errors":{"Demo":["Zła demka."]}}')

    await expect(apiClient.postForm('/x', new FormData(), vi.fn())).rejects.toEqual(
      new ApiError(400, 'Zła demka.'),
    )
  })
})
