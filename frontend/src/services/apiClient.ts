import { useListLimitStore } from '../components/useListLimitStore'
import { API_ENDPOINTS, API_SETTINGS, STORAGE_KEYS } from '../constants'
import { legacyToken, renewSession } from './sessionRenewal'
import { NO_RESPONSE_MESSAGE } from './uploadWatchdog'
import { xhrFetch } from './xhrFetch'

export class ApiError extends Error {
  readonly status: number

  constructor(status: number, message: string) {
    super(message)
    this.status = status
  }
}

/** Reports how much of a request body has been sent, as a 0–1 fraction. */
type UploadProgress = (fraction: number) => void

function send(path: string, init?: RequestInit, onUploadProgress?: UploadProgress): Promise<Response> {
  // A FormData body needs the browser to set its own multipart boundary — an explicit
  // Content-Type here would break that, so it's only added for JSON bodies.
  const isFormData = init?.body instanceof FormData

  const token = legacyToken()

  const url = `${API_SETTINGS.baseUrl}${path}`
  const headers = {
    ...(isFormData ? {} : { 'Content-Type': 'application/json' }),
    ...(token ? { Authorization: `Bearer ${token}` } : {}),
    ...(init?.headers as Record<string, string> | undefined),
  }

  if (onUploadProgress && init?.body instanceof FormData) {
    return xhrFetch(
      url,
      { method: init.method, headers, body: init.body, signal: init.signal },
      onUploadProgress,
    )
  }

  return fetch(url, { ...init, credentials: 'include', headers })
}

/**
 * Answers a 401 of a signed-in request: repeats it once if the session could be renewed. A 401 is returned before
 * the server does anything, so repeating is safe.
 */
async function retryAfter401(
  path: string,
  init?: RequestInit,
  onUploadProgress?: UploadProgress,
): Promise<Response | null> {
  const outcome = await renewSession()
  // For the refresh endpoint the renewal was the request itself, and its answer is already stored.
  if (outcome !== 'renewed' || path === API_ENDPOINTS.auth.refresh) return null

  return send(path, init, onUploadProgress)
}

/** Replaces the browser's "Failed to fetch" with a message the user can act on; aborts pass through unchanged. */
function explainNetworkError(error: unknown): never {
  if (error instanceof DOMException && error.name === 'TimeoutError') {
    throw new ApiError(0, NO_RESPONSE_MESSAGE)
  }
  if (!(error instanceof TypeError)) throw error
  throw new ApiError(0, 'Brak połączenia z serwerem. Sprawdź internet i spróbuj ponownie.')
}

/** Thin fetch wrapper: adds the base URL, session cookie, and JSON parsing/error handling shared by every API module. */
async function request<TResponse>(
  path: string,
  init?: RequestInit,
  onUploadProgress?: UploadProgress,
): Promise<TResponse> {
  const signedIn = localStorage.getItem(STORAGE_KEYS.session) !== null || legacyToken() !== null
  let response = await send(path, init, onUploadProgress).catch(explainNetworkError)

  // A 403 is deliberately left alone: that's a Guest hitting team data, handled by ProtectedRoute.
  if (response.status === 401 && signedIn) {
    response = (await retryAfter401(path, init, onUploadProgress).catch(explainNetworkError)) ?? response
  }

  if (!response.ok) {
    const problem = await response.json().catch(() => null)
    // A ValidationProblemDetails carries the domain's own (Polish) message under errors[code][0] and leaves detail
    // empty — without this, every validation failure would surface as ASP.NET's generic English title instead.
    const validationMessage = problem?.errors
      ? Object.values(problem.errors as Record<string, string[]>)[0]?.[0]
      : undefined
    throw new ApiError(
      response.status,
      validationMessage ??
        problem?.detail ??
        // The server rejects an oversized body before any handler runs, so it may carry no message of its own.
        (response.status === 413
          ? 'Przesyłane dane są zbyt duże.'
          : (problem?.title ?? 'Nie udało się wykonać tej operacji. Spróbuj ponownie.')),
    )
  }

  if (response.status === 204) {
    return undefined as TResponse
  }

  const data: unknown = await response.json()
  const limit = Number(response.headers?.get('X-Result-Limit'))
  if (limit > 0 && Array.isArray(data) && data.length >= limit) {
    useListLimitStore.getState().report(limit)
  }

  return data as TResponse
}

/** A limit for requests that must not keep a progress bar waiting for ever. */
function withTimeout(timeoutMs: number | undefined): RequestInit {
  return timeoutMs ? { signal: AbortSignal.timeout(timeoutMs) } : {}
}

export const apiClient = {
  get: <TResponse>(path: string, timeoutMs?: number) =>
    request<TResponse>(path, { method: 'GET', ...withTimeout(timeoutMs) }),
  post: <TResponse>(path: string, body: unknown, timeoutMs?: number) =>
    request<TResponse>(path, { method: 'POST', body: JSON.stringify(body), ...withTimeout(timeoutMs) }),
  postForm: <TResponse>(
    path: string,
    formData: FormData,
    onUploadProgress?: UploadProgress,
    signal?: AbortSignal,
  ) => request<TResponse>(path, { method: 'POST', body: formData, signal }, onUploadProgress),
  patch: <TResponse>(path: string, body: unknown) =>
    request<TResponse>(path, { method: 'PATCH', body: JSON.stringify(body) }),
  put: <TResponse>(path: string, body: unknown) =>
    request<TResponse>(path, { method: 'PUT', body: JSON.stringify(body) }),
  // keepalive: a delete still waiting for its undo window is sent while the page closes.
  delete: <TResponse>(path: string) => request<TResponse>(path, { method: 'DELETE', keepalive: true }),
}
