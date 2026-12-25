import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { useEffect, useState, type PropsWithChildren } from 'react'
import { QUERY_SETTINGS } from '../constants'
import { useAuthStore } from '../features/auth/stores/useAuthStore'
import { ApiError } from '../services/apiClient'

/** Retries network failures and server errors once; a 4xx answer will not change by asking again. */
function shouldRetry(failureCount: number, error: Error): boolean {
  const isClientError = error instanceof ApiError && error.status < 500
  return !isClientError && failureCount < QUERY_SETTINGS.retries
}

/** Provides a single TanStack Query client for the app's lifetime. */
export function QueryProvider({ children }: PropsWithChildren) {
  const [queryClient] = useState(
    () =>
      new QueryClient({
        defaultOptions: { queries: { staleTime: QUERY_SETTINGS.staleTimeMs, retry: shouldRetry } },
      }),
  )

  // Cached data belongs to one account: the next person on this device must not see it.
  useEffect(
    () =>
      useAuthStore.subscribe((state, previous) => {
        if (!previous.userId || state.userId === previous.userId) return
        if (state.userId) void queryClient.resetQueries()
        else queryClient.clear()
      }),
    [queryClient],
  )

  return <QueryClientProvider client={queryClient}>{children}</QueryClientProvider>
}
