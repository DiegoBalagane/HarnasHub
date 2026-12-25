import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { useState, type PropsWithChildren } from 'react'
import { QUERY_SETTINGS } from '../constants'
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

  return <QueryClientProvider client={queryClient}>{children}</QueryClientProvider>
}
