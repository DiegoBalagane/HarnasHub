import { Card } from '../../../components/ui/Card'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { useRoster } from '../hooks/useRoster'
import { useUpdateOwnPinColor } from '../hooks/useRosterOptimistic'
import { pinColorLabels } from '../labels'
import { PinColorPicker } from './PinColorPicker'

/** A Main-roster player picks their map-radar pin colour; it saves at once. */
export function PinColorSettings() {
  const userId = useAuthStore((state) => state.userId)
  const { data: roster } = useRoster()
  const updatePinColor = useUpdateOwnPinColor()
  const me = roster?.find((member) => member.id === userId)

  if (!me) return null

  const isMain = me.rosterSlot === 'Main'

  return (
    <Card className="flex flex-col gap-3">
      <div>
        <h2 className="font-semibold">Kolor pinezki na mapie</h2>
        <p className="text-sm text-text-muted">
          {isMain
            ? `Zapisuje się od razu. Wybrany: ${me.pinColor ? pinColorLabels[me.pinColor] : 'brak'}.`
            : 'Dostępne tylko dla głównego składu.'}
        </p>
      </div>
      <PinColorPicker
        value={me.pinColor}
        onChange={(color) => updatePinColor.mutate(color)}
        disabled={!isMain}
      />
    </Card>
  )
}
