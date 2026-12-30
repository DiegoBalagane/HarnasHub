import { Button } from '../../../components/ui/Button'
import { Card } from '../../../components/ui/Card'
import { NadeMedia } from './NadeMedia'
import { NadeSkillBar } from './NadeSkillBar'
import type { NadeEntry } from '../../../services/nadesApi'
import { grenadeTypeLabels } from '../labels'

interface NadeDetailsProps {
  nade: NadeEntry
  /** Present when the viewer may take the pin off the radar. */
  onClearPosition?: () => void
  isClearing: boolean
  /** Present when the viewer may change the entry. */
  onEdit?: () => void
  onClose: () => void
}

/** Video and description of the grenade whose pin was picked. */
export function NadeDetails({ nade, onClearPosition, isClearing, onEdit, onClose }: NadeDetailsProps) {
  return (
    <Card>
      <div className="flex items-start justify-between gap-3">
        <div className="min-w-0">
          <p className="font-medium break-words">{nade.title}</p>
          <p className="text-sm text-text-muted">{grenadeTypeLabels[nade.type]}</p>
        </div>
        <Button variant="ghost" size="sm" onClick={onClose}>
          Zamknij
        </Button>
      </div>
      {nade.description && <p className="mt-2 text-sm text-text-muted">{nade.description}</p>}
      {nade.throwX == null && (
        <p className="mt-2 text-sm text-text-muted">
          Nie zaznaczono, skąd się rzuca, więc nie widać toru lotu.
          {onEdit && ' Dodasz to przyciskiem „Edytuj”.'}
        </p>
      )}
      <NadeMedia key={nade.id} nade={nade} className="mt-3" />
      <NadeSkillBar key={`skill-${nade.id}`} nadeId={nade.id} />
      <div className="mt-3 flex flex-wrap gap-2">
        {onEdit && (
          <Button variant="secondary" size="sm" onClick={onEdit}>
            Edytuj
          </Button>
        )}
        {onClearPosition && (
          <Button variant="ghost" size="sm" disabled={isClearing} onClick={onClearPosition}>
            Usuń pozycję z mapy
          </Button>
        )}
      </div>
    </Card>
  )
}
