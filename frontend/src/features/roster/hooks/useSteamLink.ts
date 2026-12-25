import { useEffect } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { STORAGE_KEYS } from '../../../constants'
import { rosterApi } from '../../../services/rosterApi'
import { steamLinkApi } from '../../../services/steamLinkApi'
import { useAuthStore } from '../../auth/stores/useAuthStore'

/** Starts "Connect Steam" and leaves for Steam in the same window, so an installed app keeps its context. */
export function useSteamConnect() {
  const { mutate, reset, isPending, isSuccess, error } = useMutation({
    mutationFn: steamLinkApi.start,
    onSuccess: ({ authorizationUrl }) => window.location.assign(authorizationUrl),
  })

  // Coming back with the browser's Back button restores the page as it was left, so unlock the button.
  useEffect(() => {
    function handlePageShow(event: PageTransitionEvent) {
      if (event.persisted) reset()
    }

    window.addEventListener('pageshow', handlePageShow)
    return () => window.removeEventListener('pageshow', handlePageShow)
  }, [reset])

  return { connect: () => mutate(), isRedirecting: isPending || isSuccess, error }
}

/** Sends Steam's response back to the server, which verifies it and saves the link. */
export function useCompleteSteamLink() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({ state, parameters }: { state: string; parameters: Record<string, string> }) =>
      steamLinkApi.complete(state, parameters),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['roster'] }),
  })
}

/** Disconnects the caller's Steam account and brings the dashboard reminder back right away. */
export function useUnlinkSteam() {
  const queryClient = useQueryClient()
  const userId = useAuthStore((state) => state.userId)

  return useMutation({
    mutationFn: (previousBelongedToMember: boolean) => rosterApi.unlinkMySteam(previousBelongedToMember),
    onSuccess: () => {
      if (userId) localStorage.removeItem(STORAGE_KEYS.steamBannerSnoozedUntil(userId))
      return queryClient.invalidateQueries({ queryKey: ['roster'] })
    },
  })
}
