import { watchUpload } from './uploadWatchdog'

/** fetch() for request bodies whose upload progress matters: XMLHttpRequest is the only transport that reports it. */
export function xhrFetch(
  url: string,
  init: {
    method?: string
    headers: Record<string, string>
    body: XMLHttpRequestBodyInit
    signal?: AbortSignal | null
  },
  onUploadProgress: (fraction: number) => void,
): Promise<Response> {
  return new Promise((resolve, reject) => {
    const xhr = new XMLHttpRequest()
    xhr.open(init.method ?? 'POST', url)
    xhr.withCredentials = true
    for (const [name, value] of Object.entries(init.headers)) xhr.setRequestHeader(name, value)
    if (init.signal?.aborted) return reject(new DOMException('Upload aborted', 'AbortError'))
    const watchdog = watchUpload(xhr, reject)
    xhr.upload.onload = watchdog.sent
    xhr.upload.onprogress = (event) => {
      watchdog.moving()
      if (event.lengthComputable) onUploadProgress(event.loaded / event.total)
    }
    xhr.onload = () => {
      watchdog.stop()
      const headers = new Headers()
      for (const line of xhr
        .getAllResponseHeaders()
        .trim()
        .split(/[\r\n]+/)) {
        const separator = line.indexOf(':')
        if (separator > 0) headers.append(line.slice(0, separator), line.slice(separator + 1).trim())
      }
      resolve(new Response(xhr.status === 204 ? null : xhr.responseText, { status: xhr.status, headers }))
    }
    xhr.onerror = () => {
      watchdog.stop()
      reject(new TypeError('Failed to fetch'))
    }
    xhr.onabort = () => {
      watchdog.stop()
      reject(new DOMException('Upload aborted', 'AbortError'))
    }
    init.signal?.addEventListener('abort', () => xhr.abort())
    xhr.send(init.body)
  })
}
