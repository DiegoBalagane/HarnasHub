import { memo } from 'react'
import { Badge, type BadgeTone } from '../../../components/ui/Badge'
import type { IconName } from '../../../components/ui/iconPaths'
import type { EvidenceLevel } from '../../../services/bestPlaysApi'
import { evidenceLabels } from '../labels'

const looks: Record<EvidenceLevel, { tone: BadgeTone; icon: IconName }> = {
  Confirmed: { tone: 'success', icon: 'check' },
  Frequent: { tone: 'info', icon: 'check' },
  Preliminary: { tone: 'warning', icon: 'alert' },
  Example: { tone: 'warning', icon: 'alert' },
}

/** How far a result can be trusted, with an icon so colour is not the only signal. */
export const EvidenceBadge = memo(function EvidenceBadge({ evidence }: { evidence: EvidenceLevel }) {
  return <Badge {...looks[evidence]}>{evidenceLabels[evidence]}</Badge>
})
