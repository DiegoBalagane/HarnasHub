import { memo } from 'react'
import { Badge } from '../../../components/ui/Badge'
import type { EvidenceLevel } from '../../../services/bestPlaysApi'
import { evidenceLabels } from '../labels'

/** How far a result can be trusted, with an icon so colour is not the only signal. */
export const EvidenceBadge = memo(function EvidenceBadge({ evidence }: { evidence: EvidenceLevel }) {
  return evidence === 'Confirmed' ? (
    <Badge tone="success" icon="check">
      {evidenceLabels[evidence]}
    </Badge>
  ) : (
    <Badge tone="warning" icon="alert">
      {evidenceLabels[evidence]}
    </Badge>
  )
})
