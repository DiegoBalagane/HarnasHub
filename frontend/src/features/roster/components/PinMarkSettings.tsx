import { useState } from 'react'
import { Button } from '../../../components/ui/Button'
import { Card } from '../../../components/ui/Card'
import { Input } from '../../../components/ui/Input'
import { toast } from '../../../components/ui/toastStore'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { useRoster, useUpdateOwnPinMark } from '../hooks/useRoster'
import { useUnsavedWork } from '../../../components/useUnsavedWork'

/** Lets any roster member pick a single character shown on their map-radar pin instead of auto-generated initials. */
export function PinMarkSettings() {
  const userId = useAuthStore((state) => state.userId)
  const { data: roster } = useRoster()
  const updatePinMark = useUpdateOwnPinMark()
  const me = roster?.find((member) => member.id === userId)
  const [mark, setMark] = useState(me?.pinMark ?? '')
  useUnsavedWork(mark.trim() !== (me?.pinMark ?? ''))

  // `me` only resolves once the roster query lands, which is after this component's first
  // render — without this, the field stays stuck on the empty initial state forever.
  const [syncedValue, setSyncedValue] = useState(me?.pinMark)
  if (me?.pinMark !== syncedValue) {
    setSyncedValue(me?.pinMark)
    setMark(me?.pinMark ?? '')
  }

  if (!me) {
    return null
  }

  // Counts grapheme clusters rather than raw characters, so a single emoji (which can span a
  // surrogate pair plus modifiers) still counts as "one", matching the backend's own check.
  function firstGrapheme(value: string): string {
    const [first] = new Intl.Segmenter(undefined, { granularity: 'grapheme' }).segment(value)
    return first?.segment ?? ''
  }

  function save() {
    updatePinMark.mutate(mark.trim() === '' ? null : mark.trim(), {
      onSuccess: () => toast('Zapisano znak.', { tone: 'success' }),
    })
  }

  return (
    <Card className="flex flex-col gap-3">
      <div>
        <h2 className="font-semibold">Znak na pinezce</h2>
        <p className="text-sm text-text-muted">
          Jeden znak (cyfra, litera lub emoji) na Twojej pinezce zamiast inicjałów. Pinezkę widać w Playbook →
          Pozycje.
        </p>
      </div>

      <div className="flex flex-wrap items-center gap-2">
        <Input
          aria-label="Znak na pinezce"
          maxLength={8}
          placeholder="np. 7"
          value={mark}
          onChange={(event) => setMark(firstGrapheme(event.target.value))}
          className="w-20! text-center"
        />
        <Button isLoading={updatePinMark.isPending} onClick={save}>
          Zapisz
        </Button>
        {me.pinMark && (
          <Button
            variant="secondary"
            disabled={updatePinMark.isPending}
            onClick={() => {
              setMark('')
              updatePinMark.mutate(null)
            }}
          >
            Usuń
          </Button>
        )}
      </div>

      {updatePinMark.isError && <p className="text-sm text-danger-400">{updatePinMark.error.message}</p>}
    </Card>
  )
}
