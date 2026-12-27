import { memo } from 'react'
import { Badge } from '../../../components/ui/Badge'
import type { EvidenceLevel } from '../../../services/bestPlaysApi'

/** "Potwierdzone" or "Wstępne", with an icon so colour is not the only signal. */
export const EvidenceBadge = memo(function EvidenceBadge({ evidence }: { evidence: EvidenceLevel }) {
  return evidence === 'Confirmed' ? (
    <Badge tone="success" icon="check">
      Potwierdzone
    </Badge>
  ) : (
    <Badge tone="warning" icon="alert">
      Wstępne
    </Badge>
  )
})
