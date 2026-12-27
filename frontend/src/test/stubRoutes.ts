import { vi } from 'vitest'

/** A fetch mock answering by URL fragment; the first matching fragment wins and anything else is an empty list. */
export function stubRoutes(routes: Record<string, unknown>) {
  const fetchMock = vi.fn(async (input: string | URL | Request, _init?: RequestInit) => {
    const url = String(input)
    const match = Object.keys(routes).find((fragment) => url.includes(fragment))
    return new Response(JSON.stringify(match === undefined ? [] : routes[match]), { status: 200 })
  })
  vi.stubGlobal('fetch', fetchMock)
  return fetchMock
}

/** The method, URL and parsed body of every request that changes something. */
export function writes(fetchMock: ReturnType<typeof stubRoutes>) {
  return fetchMock.mock.calls
    .filter(([, init]) => init?.method && init.method !== 'GET')
    .map(([url, init]) => ({
      method: init!.method,
      url: String(url),
      body: init!.body ? JSON.parse(String(init!.body)) : undefined,
    }))
}
