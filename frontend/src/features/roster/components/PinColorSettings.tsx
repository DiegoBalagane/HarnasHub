import { Card } from '../../../components/ui/Card'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { useRoster } from '../hooks/useRoster'
import { useUpdateOwnPinColor } from '../hooks/useRosterOptimistic'
import { pinColorLabels } from '../labels'
import { PinColorPicker } from './PinColorPicker'

/** A member picks their own map-radar pin colour; it saves at once. */
export function PinColorSettings() {
  const userId = useAuthStore((state) => state.userId)
  const { data: roster } = useRoster()
  const updatePinColor = useUpdateOwnPinColor()
  const me = roster?.find((member) => member.id === userId)

  if (!me) return null

  return (
    <Card className="flex flex-col gap-3">
      <div>
        <h2 className="font-semibold">Kolor pinezki na mapie</h2>
        <p className="text-sm text-text-muted">
          Zapisuje się od razu. Wybrany: {me.pinColor ? pinColorLabels[me.pinColor] : 'brak'}. Pinezkę widać w
          Playbook → Pozycje.
        </p>
      </div>
      <PinColorPicker value={me.pinColor} onChange={(color) => updatePinColor.mutate(color)} />
    </Card>
  )
}
