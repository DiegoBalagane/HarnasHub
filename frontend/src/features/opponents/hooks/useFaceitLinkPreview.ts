import { useQuery } from '@tanstack/react-query'
import { opponentReportApi } from '../../../services/opponentReportApi'

/** A complete FACEIT team or match room link — anything shorter isn't worth a request. */
const FACEIT_LINK = /\/(teams|room)\/(\d+-)?[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}/i

/** Opponent name suggestions for a pasted FACEIT link; idle for nicknames and unfinished links. */
export function useFaceitLinkPreview(source: string) {
  return useQuery({
    queryKey: ['faceit-link-preview', source],
    queryFn: () => opponentReportApi.previewFaceitLink(source),
    enabled: FACEIT_LINK.test(source),
    retry: false,
  })
}
